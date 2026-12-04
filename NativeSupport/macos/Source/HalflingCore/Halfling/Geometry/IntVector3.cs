using System;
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
/// Stores a 3-dimensional point or displacement in space as three integer values.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[GenerateSwizzles(new string[] { "X", "Y", "Z" }, "IntVector2", new string[] { "X", "Y" })]
[GenerateSwizzles(new string[] { "X", "Y", "Z" }, "IntVector3", new string[] { "X", "Y", "Z" })]
[GenerateSwizzles(new string[] { "X", "Y", "Z" }, "IntVector4", new string[] { "X", "Y", "Z", "W" })]
public struct IntVector3 : IEquatable<IntVector3>, IComparable, IComparable<IntVector3>, IEditable, IFormattable, IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IBinarySerializable, IBaseSerializable<BinarySerializer, BinaryWriter>, IObjectBitsSerializable, IBaseSerializable<ObjectBitsSerializer, OBNode>, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>, IBinaryContentDeserializable, IBaseContentDeserializable<BinarySerializer, BinaryReader>, IObjectBitsContentDeserializable, IBaseContentDeserializable<ObjectBitsSerializer, OBNode>, IEqualityOperators<IntVector3, IntVector3, bool>, IAdditionOperators<IntVector3, IntVector3, IntVector3>, ISubtractionOperators<IntVector3, IntVector3, IntVector3>, IUnaryNegationOperators<IntVector3, IntVector3>, IMultiplyOperators<IntVector3, IntVector3, IntVector3>, IDivisionOperators<IntVector3, IntVector3, IntVector3>, IModulusOperators<IntVector3, IntVector3, IntVector3>, IMultiplyOperators<IntVector3, int, IntVector3>, IDivisionOperators<IntVector3, int, IntVector3>, IModulusOperators<IntVector3, int, IntVector3>, IAdditiveIdentity<IntVector3, IntVector3>, IMultiplicativeIdentity<IntVector3, IntVector3>
{
	public static readonly IntVector3 Zero;

	public static readonly IntVector3 One = new IntVector3(1, 1, 1);

	[Serialize(InheritMember = true)]
	[PortableHash]
	public int X;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public int Y;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public int Z;

	static IntVector3 IAdditiveIdentity<IntVector3, IntVector3>.AdditiveIdentity => Zero;

	static IntVector3 IMultiplicativeIdentity<IntVector3, IntVector3>.MultiplicativeIdentity => One;

	/// <summary>
	/// Gets a IntVector2 corresponding to the (X, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector2 XX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector2(X, X);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector2 corresponding to the (X, Y) components of this IntVector3.
	/// </summary>
	public IntVector2 XY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector2(X, Y);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			X = value.X;
			Y = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a IntVector2 corresponding to the (X, Z) components of this IntVector3.
	/// </summary>
	public IntVector2 XZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector2(X, Z);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			X = value.X;
			Z = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a IntVector2 corresponding to the (Y, X) components of this IntVector3.
	/// </summary>
	public IntVector2 YX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector2(Y, X);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Y = value.X;
			X = value.Y;
		}
	}

	/// <summary>
	/// Gets a IntVector2 corresponding to the (Y, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector2 YY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector2(Y, Y);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector2 corresponding to the (Y, Z) components of this IntVector3.
	/// </summary>
	public IntVector2 YZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector2(Y, Z);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Y = value.X;
			Z = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a IntVector2 corresponding to the (Z, X) components of this IntVector3.
	/// </summary>
	public IntVector2 ZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector2(Z, X);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Z = value.X;
			X = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a IntVector2 corresponding to the (Z, Y) components of this IntVector3.
	/// </summary>
	public IntVector2 ZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector2(Z, Y);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Z = value.X;
			Y = value.Y;
		}
	}

	/// <summary>
	/// Gets a IntVector2 corresponding to the (Z, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector2 ZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector2(Z, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector3 corresponding to the (X, X, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector3 XXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(X, X, X);
		}
	}

	/// <summary>
	/// Gets a IntVector3 corresponding to the (X, X, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector3 XXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(X, X, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector3 corresponding to the (X, X, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector3 XXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(X, X, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector3 corresponding to the (X, Y, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector3 XYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(X, Y, X);
		}
	}

	/// <summary>
	/// Gets a IntVector3 corresponding to the (X, Y, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector3 XYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(X, Y, Y);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector3 corresponding to the (X, Y, Z) components of this IntVector3.
	/// </summary>
	public IntVector3 XYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector3(X, Y, Z);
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
	/// Gets a IntVector3 corresponding to the (X, Z, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector3 XZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(X, Z, X);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector3 corresponding to the (X, Z, Y) components of this IntVector3.
	/// </summary>
	public IntVector3 XZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector3(X, Z, Y);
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
	/// Gets a IntVector3 corresponding to the (X, Z, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector3 XZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(X, Z, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector3 corresponding to the (Y, X, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector3 YXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(Y, X, X);
		}
	}

	/// <summary>
	/// Gets a IntVector3 corresponding to the (Y, X, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector3 YXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(Y, X, Y);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector3 corresponding to the (Y, X, Z) components of this IntVector3.
	/// </summary>
	public IntVector3 YXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector3(Y, X, Z);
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
	/// Gets a IntVector3 corresponding to the (Y, Y, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector3 YYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(Y, Y, X);
		}
	}

	/// <summary>
	/// Gets a IntVector3 corresponding to the (Y, Y, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector3 YYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(Y, Y, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector3 corresponding to the (Y, Y, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector3 YYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(Y, Y, Z);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector3 corresponding to the (Y, Z, X) components of this IntVector3.
	/// </summary>
	public IntVector3 YZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector3(Y, Z, X);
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
	/// Gets a IntVector3 corresponding to the (Y, Z, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector3 YZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(Y, Z, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector3 corresponding to the (Y, Z, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector3 YZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(Y, Z, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector3 corresponding to the (Z, X, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector3 ZXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(Z, X, X);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector3 corresponding to the (Z, X, Y) components of this IntVector3.
	/// </summary>
	public IntVector3 ZXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector3(Z, X, Y);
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
	/// Gets a IntVector3 corresponding to the (Z, X, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector3 ZXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(Z, X, Z);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector3 corresponding to the (Z, Y, X) components of this IntVector3.
	/// </summary>
	public IntVector3 ZYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector3(Z, Y, X);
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
	/// Gets a IntVector3 corresponding to the (Z, Y, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector3 ZYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(Z, Y, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector3 corresponding to the (Z, Y, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector3 ZYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(Z, Y, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector3 corresponding to the (Z, Z, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector3 ZZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(Z, Z, X);
		}
	}

	/// <summary>
	/// Gets a IntVector3 corresponding to the (Z, Z, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector3 ZZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(Z, Z, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector3 corresponding to the (Z, Z, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector3 ZZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(Z, Z, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, X, X, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 XXXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, X, X, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, X, X, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 XXXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, X, X, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, X, X, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 XXXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, X, X, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, X, Y, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 XXYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, X, Y, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, X, Y, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 XXYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, X, Y, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, X, Y, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 XXYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, X, Y, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, X, Z, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 XXZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, X, Z, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, X, Z, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 XXZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, X, Z, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, X, Z, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 XXZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, X, Z, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, Y, X, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 XYXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, Y, X, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, Y, X, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 XYXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, Y, X, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, Y, X, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 XYXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, Y, X, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, Y, Y, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 XYYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, Y, Y, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, Y, Y, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 XYYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, Y, Y, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, Y, Y, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 XYYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, Y, Y, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, Y, Z, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 XYZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, Y, Z, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, Y, Z, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 XYZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, Y, Z, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, Y, Z, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 XYZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, Y, Z, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, Z, X, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 XZXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, Z, X, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, Z, X, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 XZXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, Z, X, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, Z, X, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 XZXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, Z, X, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, Z, Y, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 XZYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, Z, Y, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, Z, Y, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 XZYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, Z, Y, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, Z, Y, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 XZYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, Z, Y, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, Z, Z, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 XZZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, Z, Z, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, Z, Z, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 XZZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, Z, Z, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, Z, Z, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 XZZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, Z, Z, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, X, X, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 YXXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, X, X, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, X, X, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 YXXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, X, X, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, X, X, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 YXXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, X, X, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, X, Y, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 YXYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, X, Y, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, X, Y, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 YXYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, X, Y, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, X, Y, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 YXYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, X, Y, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, X, Z, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 YXZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, X, Z, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, X, Z, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 YXZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, X, Z, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, X, Z, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 YXZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, X, Z, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, Y, X, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 YYXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, Y, X, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, Y, X, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 YYXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, Y, X, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, Y, X, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 YYXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, Y, X, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, Y, Y, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 YYYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, Y, Y, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, Y, Y, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 YYYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, Y, Y, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, Y, Y, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 YYYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, Y, Y, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, Y, Z, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 YYZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, Y, Z, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, Y, Z, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 YYZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, Y, Z, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, Y, Z, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 YYZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, Y, Z, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, Z, X, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 YZXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, Z, X, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, Z, X, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 YZXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, Z, X, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, Z, X, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 YZXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, Z, X, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, Z, Y, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 YZYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, Z, Y, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, Z, Y, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 YZYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, Z, Y, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, Z, Y, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 YZYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, Z, Y, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, Z, Z, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 YZZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, Z, Z, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, Z, Z, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 YZZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, Z, Z, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, Z, Z, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 YZZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, Z, Z, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, X, X, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 ZXXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, X, X, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, X, X, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 ZXXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, X, X, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, X, X, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 ZXXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, X, X, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, X, Y, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 ZXYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, X, Y, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, X, Y, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 ZXYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, X, Y, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, X, Y, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 ZXYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, X, Y, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, X, Z, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 ZXZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, X, Z, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, X, Z, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 ZXZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, X, Z, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, X, Z, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 ZXZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, X, Z, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, Y, X, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 ZYXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, Y, X, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, Y, X, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 ZYXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, Y, X, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, Y, X, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 ZYXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, Y, X, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, Y, Y, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 ZYYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, Y, Y, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, Y, Y, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 ZYYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, Y, Y, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, Y, Y, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 ZYYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, Y, Y, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, Y, Z, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 ZYZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, Y, Z, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, Y, Z, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 ZYZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, Y, Z, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, Y, Z, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 ZYZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, Y, Z, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, Z, X, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 ZZXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, Z, X, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, Z, X, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 ZZXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, Z, X, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, Z, X, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 ZZXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, Z, X, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, Z, Y, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 ZZYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, Z, Y, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, Z, Y, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 ZZYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, Z, Y, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, Z, Y, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 ZZYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, Z, Y, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, Z, Z, X) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 ZZZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, Z, Z, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, Z, Z, Y) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 ZZZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, Z, Z, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, Z, Z, Z) components of this IntVector3.
	/// </summary>
	public readonly IntVector4 ZZZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, Z, Z, Z);
		}
	}

	/// <summary>
	/// Creates a new IntVector3 from the specified x, y, and z values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public IntVector3(int x, int y, int z)
	{
		X = x;
		Y = y;
		Z = z;
	}

	/// <summary>
	/// Creates a new IntVector3 with all X, Y, and Z components initialized to the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public IntVector3(int xyz)
	{
		X = xyz;
		Y = xyz;
		Z = xyz;
	}

	/// <summary>
	/// Creates a new IntVector3 from the specified IntVector2 and z values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public IntVector3(in IntVector2 xy, int z)
	{
		X = xy.X;
		Y = xy.Y;
		Z = z;
	}

	/// <summary>
	/// Creates a new IntVector3 from the specified IntVector2 and z values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public IntVector3(int x, in IntVector2 yz)
	{
		X = x;
		Y = yz.X;
		Z = yz.Y;
	}

	/// <summary>
	/// Deconstructs this IntVector3 into its component values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly void Deconstruct(out int x, out int y, out int z)
	{
		x = X;
		y = Y;
		z = Z;
	}

	/// <summary>
	/// Returns whether this IntVector3 is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is IntVector3 iv)
		{
			return Equals(in iv);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this IntVector3 is equal to the specified IntVector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Equals(in IntVector3 v)
	{
		if (X.Equals(v.X) && Y.Equals(v.Y))
		{
			return Z.Equals(v.Z);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this IntVector3 is equal to the specified IntVector3.
	/// </summary>
	bool IEquatable<IntVector3>.Equals(IntVector3 other)
	{
		return Equals(in other);
	}

	/// <summary>
	/// Compares this IntVector3 to the specified object.
	/// </summary>
	readonly int IComparable.CompareTo(object? obj)
	{
		return CompareTo((IntVector3)obj);
	}

	/// <summary>
	/// Compares this IntVector3 to the specified IntVector3.
	/// </summary>
	public readonly int CompareTo(in IntVector3 v)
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
	/// Compares this IntVector3 to the specified IntVector3.
	/// </summary>
	int IComparable<IntVector3>.CompareTo(IntVector3 other)
	{
		return CompareTo(in other);
	}

	/// <summary>
	/// Returns the hash code for this IntVector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override readonly int GetHashCode()
	{
		int hash = 17;
		hash = hash * 23 + X.GetHashCode();
		hash = hash * 23 + Y.GetHashCode();
		return hash * 23 + Z.GetHashCode();
	}

	/// <summary>
	/// Returns the result of this IntVector3 reflected about the specified normal.
	/// </summary>
	public readonly IntVector3 Reflect(in IntVector3 normal)
	{
		int dot = Dot(in normal);
		return new IntVector3(X - 2 * dot * normal.X, Y - 2 * dot * normal.Y, Z - 2 * dot * normal.Z);
	}

	/// <summary>
	/// Returns the dot product of this IntVector3 and the specified IntVector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly int Dot(in IntVector3 v)
	{
		return X * v.X + Y * v.Y + Z * v.Z;
	}

	/// <summary>
	/// Returns the cross product of this IntVector3 and the specified IntVector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly IntVector3 Cross(in IntVector3 v)
	{
		return new IntVector3(Y * v.Z - v.Y * Z, X * v.Z - v.X * Z, X * v.Y - v.X * Y);
	}

	/// <summary>
	/// Returns the "manhattan" distance from this point IntVector3 to the specified point IntVector3,
	/// which is the distance travelled if you could only move along the axes and not diagonally.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly int ManhattanDistanceTo(in IntVector3 v)
	{
		return Mathx.Abs(X - v.X) + Mathx.Abs(Y - v.Y) + Mathx.Abs(Z - v.Z);
	}

	/// <summary>
	/// Returns the string representation of this IntVector3.
	/// </summary>
	public override readonly string ToString()
	{
		return $"{{X={X}, Y={Y}, Z={Z}}}";
	}

	/// <summary>
	/// Returns the string representation of this IntVector3 using the specified formatting.
	/// </summary>
	public readonly string ToString(string format)
	{
		return $"{{X={X.ToString(format)}, Y={Y.ToString(format)}, Z={Z.ToString(format)}}}";
	}

	/// <summary>
	/// Returns the string representation of this IntVector3.
	/// </summary>
	public readonly string ToString(IFormatProvider provider)
	{
		return $"{{X={X.ToString(provider)}, Y={Y.ToString(provider)}, Z={Z.ToString(provider)}}}";
	}

	/// <summary>
	/// Returns the string representation of this IntVector3 using the specified formatting.
	/// </summary>
	public readonly string ToString(string? format, IFormatProvider? provider)
	{
		return $"{{X={X.ToString(format, provider)}, Y={Y.ToString(format, provider)}, Z={Z.ToString(format, provider)}}}";
	}

	/// <summary>
	/// Writes this IntVector3 to the specified ObjectText node.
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
			X = s.ReadFromPath<int>(g, "X", ReadFlags.None, null, member);
			Y = s.ReadFromPath<int>(g, "Y", ReadFlags.None, null, member);
			Z = s.ReadFromPath<int>(g, "Z", ReadFlags.None, null, member);
			return;
		}
		if (source is OTListNode l)
		{
			X = s.ReadFromPath<int>(l, "0", ReadFlags.None, null, member);
			Y = s.ReadFromPath<int>(l, "1", ReadFlags.None, null, member);
			Z = s.ReadFromPath<int>(l, "2", ReadFlags.None, null, member);
			return;
		}
		throw new DeserializeException("Cannot deserialize an IntVector3 from the node at path " + source.PathAndPosWithFile + ".");
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<BinarySerializer, BinaryReader>.ReadContentFrom(BinarySerializer s, BinaryReader source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		X = source.ReadInt32();
		Y = source.ReadInt32();
		Z = source.ReadInt32();
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectBitsSerializer, OBNode>.ReadContentFrom(ObjectBitsSerializer s, OBNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryReader reader = source.GetDataReader();
		X = reader.ReadInt32();
		Y = reader.ReadInt32();
		Z = reader.ReadInt32();
	}

	/// <summary>
	/// Returns an IntVector3 where each component is the minimum of the corresponding components in the specified vectors.
	/// </summary>
	public static IntVector3 Min(in IntVector3 a, in IntVector3 b)
	{
		return new IntVector3(Mathx.Min(a.X, b.X), Mathx.Min(a.Y, b.Y), Mathx.Min(a.Z, b.Z));
	}

	/// <summary>
	/// Returns an IntVector3 where each component is the maximum of the corresponding components in the specified vectors.
	/// </summary>
	public static IntVector3 Max(in IntVector3 a, in IntVector3 b)
	{
		return new IntVector3(Mathx.Max(a.X, b.X), Mathx.Max(a.Y, b.Y), Mathx.Max(a.Z, b.Z));
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector3 Lerp(in IntVector3 from, in IntVector3 to, double t)
	{
		t = Mathx.Min(Mathx.Max(t, 0.0), 1.0);
		return new IntVector3(from.X + (int)((double)(to.X - from.X) * t), from.Y + (int)((double)(to.Y - from.Y) * t), from.Z + (int)((double)(to.Z - from.Z) * t));
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector3 UnclampedLerp(in IntVector3 from, in IntVector3 to, float t)
	{
		return new IntVector3(from.X + (int)((float)(to.X - from.X) * t), from.Y + (int)((float)(to.Y - from.Y) * t), from.Z + (int)((float)(to.Z - from.Z) * t));
	}

	/// <summary>
	/// Returns an IntVector3 created by rounding the specified Vector3 to the nearest whole numbers.
	/// </summary>
	public static IntVector3 FromRounded(Vector3 v)
	{
		return new IntVector3((int)Mathx.Round(v.X), (int)Mathx.Round(v.Y), (int)Mathx.Round(v.Z));
	}

	/// <summary>
	/// Returns whether the specified IntVector3s are equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator ==(in IntVector3 v1, in IntVector3 v2)
	{
		if (v1.X == v2.X && v1.Y == v2.Y)
		{
			return v1.Z == v2.Z;
		}
		return false;
	}

	static bool IEqualityOperators<IntVector3, IntVector3, bool>.operator ==(IntVector3 left, IntVector3 right)
	{
		return left == right;
	}

	/// <summary>
	/// Returns whether the specified IntVector3s are not equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator !=(in IntVector3 v1, in IntVector3 v2)
	{
		if (v1.X == v2.X && v1.Y == v2.Y)
		{
			return v1.Z != v2.Z;
		}
		return true;
	}

	static bool IEqualityOperators<IntVector3, IntVector3, bool>.operator !=(IntVector3 left, IntVector3 right)
	{
		return left != right;
	}

	/// <summary>
	/// Returns the summation of the specified IntVector3s.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector3 operator +(in IntVector3 v1, in IntVector3 v2)
	{
		return new IntVector3(v1.X + v2.X, v1.Y + v2.Y, v1.Z + v2.Z);
	}

	static IntVector3 IAdditionOperators<IntVector3, IntVector3, IntVector3>.operator +(IntVector3 left, IntVector3 right)
	{
		return left + right;
	}

	/// <summary>
	/// Adds the specified IntVector3 to this IntVector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator +=(in IntVector3 v)
	{
		X += v.X;
		Y += v.Y;
		Z += v.Z;
	}

	/// <summary>
	/// Returns the subtraction of v2 from v1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector3 operator -(in IntVector3 v1, in IntVector3 v2)
	{
		return new IntVector3(v1.X - v2.X, v1.Y - v2.Y, v1.Z - v2.Z);
	}

	static IntVector3 ISubtractionOperators<IntVector3, IntVector3, IntVector3>.operator -(IntVector3 left, IntVector3 right)
	{
		return left - right;
	}

	/// <summary>
	/// Subtracts the specified IntVector3 from this IntVector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator -=(in IntVector3 v)
	{
		X -= v.X;
		Y -= v.Y;
		Z -= v.Z;
	}

	/// <summary>
	/// Returns the negation of the specified IntVector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector3 operator -(in IntVector3 v)
	{
		return new IntVector3(-v.X, -v.Y, -v.Z);
	}

	static IntVector3 IUnaryNegationOperators<IntVector3, IntVector3>.operator -(IntVector3 value)
	{
		return -value;
	}

	/// <summary>
	/// Returns the component-wise multiplication of the specified IntVector3s.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector3 operator *(in IntVector3 v1, in IntVector3 v2)
	{
		return new IntVector3(v1.X * v2.X, v1.Y * v2.Y, v1.Z * v2.Z);
	}

	static IntVector3 IMultiplyOperators<IntVector3, IntVector3, IntVector3>.operator *(IntVector3 left, IntVector3 right)
	{
		return left * right;
	}

	/// <summary>
	/// Multiplies this IntVector3 by the specified IntVector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator *=(in IntVector3 v)
	{
		X *= v.X;
		Y *= v.Y;
		Z *= v.Z;
	}

	/// <summary>
	/// Returns the component-wise division of the numerator IntVector3 by the denominator IntVector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector3 operator /(in IntVector3 numerator, in IntVector3 denominator)
	{
		return new IntVector3(numerator.X / denominator.X, numerator.Y / denominator.Y, numerator.Z / denominator.Z);
	}

	static IntVector3 IDivisionOperators<IntVector3, IntVector3, IntVector3>.operator /(IntVector3 left, IntVector3 right)
	{
		return left / right;
	}

	/// <summary>
	/// Divides this IntVector3 by the specified IntVector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator /=(in IntVector3 v)
	{
		X /= v.X;
		Y /= v.Y;
		Z /= v.Z;
	}

	/// <summary>
	/// Returns the component-wise modulus of the numerator IntVector3 by the denominator IntVector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector3 operator %(in IntVector3 numerator, in IntVector3 denominator)
	{
		return new IntVector3(numerator.X % denominator.X, numerator.Y % denominator.Y, numerator.Z % denominator.Z);
	}

	static IntVector3 IModulusOperators<IntVector3, IntVector3, IntVector3>.operator %(IntVector3 left, IntVector3 right)
	{
		return left % right;
	}

	/// <summary>
	/// Modulates this IntVector3 by the specified IntVector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator %=(in IntVector3 v)
	{
		X %= v.X;
		Y %= v.Y;
		Z %= v.Z;
	}

	/// <summary>
	/// Returns the component-wise multiplication of the specified IntVector3 and factor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector3 operator *(in IntVector3 v, int factor)
	{
		return new IntVector3(v.X * factor, v.Y * factor, v.Z * factor);
	}

	static IntVector3 IMultiplyOperators<IntVector3, int, IntVector3>.operator *(IntVector3 left, int right)
	{
		return left * right;
	}

	/// <summary>
	/// Multiplies this IntVector3 by the specified factor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator *=(int f)
	{
		X *= f;
		Y *= f;
		Z *= f;
	}

	/// <summary>
	/// Returns the component-wise multiplication of the specified factor and IntVector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector3 operator *(int factor, in IntVector3 v)
	{
		return new IntVector3(factor * v.X, factor * v.Y, factor * v.Z);
	}

	/// <summary>
	/// Returns the component-wise division of the specified IntVector3 numerator by the specified denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector3 operator /(in IntVector3 numerator, int denominator)
	{
		return new IntVector3(numerator.X / denominator, numerator.Y / denominator, numerator.Z / denominator);
	}

	static IntVector3 IDivisionOperators<IntVector3, int, IntVector3>.operator /(IntVector3 left, int right)
	{
		return left / right;
	}

	/// <summary>
	/// Divides this IntVector3 by the specified denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator /=(int f)
	{
		X /= f;
		Y /= f;
		Z /= f;
	}

	/// <summary>
	/// Returns the component-wise division of the specified numerator by the specified IntVector3 denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector3 operator /(int numerator, in IntVector3 denominator)
	{
		return new IntVector3(numerator / denominator.X, numerator / denominator.Y, numerator / denominator.Z);
	}

	/// <summary>
	/// Returns the component-wise modulus of the specified IntVector3 numerator by the specified denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector3 operator %(in IntVector3 numerator, int denominator)
	{
		return new IntVector3(numerator.X % denominator, numerator.Y % denominator, numerator.Z % denominator);
	}

	static IntVector3 IModulusOperators<IntVector3, int, IntVector3>.operator %(IntVector3 left, int right)
	{
		return left % right;
	}

	/// <summary>
	/// Modulates this IntVector3 by the specified denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator %=(int f)
	{
		X %= f;
		Y %= f;
		Z %= f;
	}

	/// <summary>
	/// Returns the component-wise modulus of the specified numerator by the specified IntVector3 denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector3 operator %(int numerator, in IntVector3 denominator)
	{
		return new IntVector3(numerator % denominator.X, numerator % denominator.Y, numerator % denominator.Z);
	}

	/// <summary>
	/// Explicitly converts an IntVector3 to an IntVector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator IntVector2(in IntVector3 v)
	{
		return new IntVector2(v.X, v.Y);
	}

	/// <summary>
	/// Implicitly converts an IntVector2 to an IntVector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator IntVector3(in IntVector2 v)
	{
		return new IntVector3(v.X, v.Y, 0);
	}

	/// <summary>
	/// Implicitly converts an IntVector3 to a Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Vector3(in IntVector3 v)
	{
		return new Vector3(v.X, v.Y, v.Z);
	}

	/// <summary>
	/// Explicitly converts a Vector3 to an IntVector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator IntVector3(in Vector3 v)
	{
		return new IntVector3((int)v.X, (int)v.Y, (int)v.Z);
	}

	/// <summary>
	/// Implicitly converts an IntVector3 to a tuple.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator (int X, int Y, int Z)(in IntVector3 v)
	{
		return (X: v.X, Y: v.Y, Z: v.Z);
	}

	/// <summary>
	/// Implicitly converts a tuple to an IntVector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator IntVector3(in (int X, int Y, int Z) tuple)
	{
		return new IntVector3(tuple.X, tuple.Y, tuple.X);
	}

	/// <summary>
	/// Implicitly converts an IntVector3 to a TVector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator TVector3<int>(in IntVector3 v)
	{
		return new TVector3<int>(v.X, v.Y, v.Z);
	}

	/// <summary>
	/// Implicitly converts a TVector3 to an IntVector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator IntVector3(in TVector3<int> v)
	{
		return new IntVector3(v.X, v.Y, v.Z);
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
				gui.Int32EditField(ref X);
			}
			using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(33.3f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
			{
				gui.Label("Y:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
				gui.Int32EditField(ref Y);
			}
			using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(33.3f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
			{
				gui.Label("Z:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
				gui.Int32EditField(ref Z);
			}
		}
		return this;
	}
}
