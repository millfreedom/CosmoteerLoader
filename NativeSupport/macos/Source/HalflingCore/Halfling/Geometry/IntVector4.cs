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
/// Stores a 4-dimensional point or displacement in space as four integer values.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[GenerateSwizzles(new string[] { "X", "Y", "Z", "W" }, "IntVector2", new string[] { "X", "Y" })]
[GenerateSwizzles(new string[] { "X", "Y", "Z", "W" }, "IntVector3", new string[] { "X", "Y", "Z" })]
[GenerateSwizzles(new string[] { "X", "Y", "Z", "W" }, "IntVector4", new string[] { "X", "Y", "Z", "W" })]
public struct IntVector4 : IEquatable<IntVector4>, IComparable, IComparable<IntVector4>, IEditable, IFormattable, IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IBinarySerializable, IBaseSerializable<BinarySerializer, BinaryWriter>, IObjectBitsSerializable, IBaseSerializable<ObjectBitsSerializer, OBNode>, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>, IBinaryContentDeserializable, IBaseContentDeserializable<BinarySerializer, BinaryReader>, IObjectBitsContentDeserializable, IBaseContentDeserializable<ObjectBitsSerializer, OBNode>, IEqualityOperators<IntVector4, IntVector4, bool>, IAdditionOperators<IntVector4, IntVector4, IntVector4>, ISubtractionOperators<IntVector4, IntVector4, IntVector4>, IUnaryNegationOperators<IntVector4, IntVector4>, IMultiplyOperators<IntVector4, IntVector4, IntVector4>, IDivisionOperators<IntVector4, IntVector4, IntVector4>, IModulusOperators<IntVector4, IntVector4, IntVector4>, IMultiplyOperators<IntVector4, int, IntVector4>, IDivisionOperators<IntVector4, int, IntVector4>, IModulusOperators<IntVector4, int, IntVector4>, IAdditiveIdentity<IntVector4, IntVector4>, IMultiplicativeIdentity<IntVector4, IntVector4>
{
	public static readonly IntVector4 Zero;

	public static readonly IntVector4 One = new IntVector4(1, 1, 1, 1);

	[Serialize(InheritMember = true)]
	[PortableHash]
	public int X;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public int Y;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public int Z;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public int W;

	static IntVector4 IAdditiveIdentity<IntVector4, IntVector4>.AdditiveIdentity => Zero;

	static IntVector4 IMultiplicativeIdentity<IntVector4, IntVector4>.MultiplicativeIdentity => One;

	/// <summary>
	/// Gets a IntVector2 corresponding to the (X, X) components of this IntVector4.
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
	/// Gets or sets a IntVector2 corresponding to the (X, Y) components of this IntVector4.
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
	/// Gets or sets a IntVector2 corresponding to the (X, Z) components of this IntVector4.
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
	/// Gets or sets a IntVector2 corresponding to the (X, W) components of this IntVector4.
	/// </summary>
	public IntVector2 XW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector2(X, W);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			X = value.X;
			W = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a IntVector2 corresponding to the (Y, X) components of this IntVector4.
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
	/// Gets a IntVector2 corresponding to the (Y, Y) components of this IntVector4.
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
	/// Gets or sets a IntVector2 corresponding to the (Y, Z) components of this IntVector4.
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
	/// Gets or sets a IntVector2 corresponding to the (Y, W) components of this IntVector4.
	/// </summary>
	public IntVector2 YW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector2(Y, W);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Y = value.X;
			W = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a IntVector2 corresponding to the (Z, X) components of this IntVector4.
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
	/// Gets or sets a IntVector2 corresponding to the (Z, Y) components of this IntVector4.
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
	/// Gets a IntVector2 corresponding to the (Z, Z) components of this IntVector4.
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
	/// Gets or sets a IntVector2 corresponding to the (Z, W) components of this IntVector4.
	/// </summary>
	public IntVector2 ZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector2(Z, W);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Z = value.X;
			W = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a IntVector2 corresponding to the (W, X) components of this IntVector4.
	/// </summary>
	public IntVector2 WX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector2(W, X);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			W = value.X;
			X = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a IntVector2 corresponding to the (W, Y) components of this IntVector4.
	/// </summary>
	public IntVector2 WY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector2(W, Y);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			W = value.X;
			Y = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a IntVector2 corresponding to the (W, Z) components of this IntVector4.
	/// </summary>
	public IntVector2 WZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector2(W, Z);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			W = value.X;
			Z = value.Y;
		}
	}

	/// <summary>
	/// Gets a IntVector2 corresponding to the (W, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector2 WW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector2(W, W);
		}
	}

	/// <summary>
	/// Gets a IntVector3 corresponding to the (X, X, X) components of this IntVector4.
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
	/// Gets a IntVector3 corresponding to the (X, X, Y) components of this IntVector4.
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
	/// Gets a IntVector3 corresponding to the (X, X, Z) components of this IntVector4.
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
	/// Gets a IntVector3 corresponding to the (X, X, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector3 XXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(X, X, W);
		}
	}

	/// <summary>
	/// Gets a IntVector3 corresponding to the (X, Y, X) components of this IntVector4.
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
	/// Gets a IntVector3 corresponding to the (X, Y, Y) components of this IntVector4.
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
	/// Gets or sets a IntVector3 corresponding to the (X, Y, Z) components of this IntVector4.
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
	/// Gets or sets a IntVector3 corresponding to the (X, Y, W) components of this IntVector4.
	/// </summary>
	public IntVector3 XYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector3(X, Y, W);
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
	/// Gets a IntVector3 corresponding to the (X, Z, X) components of this IntVector4.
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
	/// Gets or sets a IntVector3 corresponding to the (X, Z, Y) components of this IntVector4.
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
	/// Gets a IntVector3 corresponding to the (X, Z, Z) components of this IntVector4.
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
	/// Gets or sets a IntVector3 corresponding to the (X, Z, W) components of this IntVector4.
	/// </summary>
	public IntVector3 XZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector3(X, Z, W);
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
	/// Gets a IntVector3 corresponding to the (X, W, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector3 XWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(X, W, X);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector3 corresponding to the (X, W, Y) components of this IntVector4.
	/// </summary>
	public IntVector3 XWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector3(X, W, Y);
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
	/// Gets or sets a IntVector3 corresponding to the (X, W, Z) components of this IntVector4.
	/// </summary>
	public IntVector3 XWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector3(X, W, Z);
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
	/// Gets a IntVector3 corresponding to the (X, W, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector3 XWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(X, W, W);
		}
	}

	/// <summary>
	/// Gets a IntVector3 corresponding to the (Y, X, X) components of this IntVector4.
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
	/// Gets a IntVector3 corresponding to the (Y, X, Y) components of this IntVector4.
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
	/// Gets or sets a IntVector3 corresponding to the (Y, X, Z) components of this IntVector4.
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
	/// Gets or sets a IntVector3 corresponding to the (Y, X, W) components of this IntVector4.
	/// </summary>
	public IntVector3 YXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector3(Y, X, W);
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
	/// Gets a IntVector3 corresponding to the (Y, Y, X) components of this IntVector4.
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
	/// Gets a IntVector3 corresponding to the (Y, Y, Y) components of this IntVector4.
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
	/// Gets a IntVector3 corresponding to the (Y, Y, Z) components of this IntVector4.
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
	/// Gets a IntVector3 corresponding to the (Y, Y, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector3 YYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(Y, Y, W);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector3 corresponding to the (Y, Z, X) components of this IntVector4.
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
	/// Gets a IntVector3 corresponding to the (Y, Z, Y) components of this IntVector4.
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
	/// Gets a IntVector3 corresponding to the (Y, Z, Z) components of this IntVector4.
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
	/// Gets or sets a IntVector3 corresponding to the (Y, Z, W) components of this IntVector4.
	/// </summary>
	public IntVector3 YZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector3(Y, Z, W);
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
	/// Gets or sets a IntVector3 corresponding to the (Y, W, X) components of this IntVector4.
	/// </summary>
	public IntVector3 YWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector3(Y, W, X);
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
	/// Gets a IntVector3 corresponding to the (Y, W, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector3 YWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(Y, W, Y);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector3 corresponding to the (Y, W, Z) components of this IntVector4.
	/// </summary>
	public IntVector3 YWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector3(Y, W, Z);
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
	/// Gets a IntVector3 corresponding to the (Y, W, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector3 YWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(Y, W, W);
		}
	}

	/// <summary>
	/// Gets a IntVector3 corresponding to the (Z, X, X) components of this IntVector4.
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
	/// Gets or sets a IntVector3 corresponding to the (Z, X, Y) components of this IntVector4.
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
	/// Gets a IntVector3 corresponding to the (Z, X, Z) components of this IntVector4.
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
	/// Gets or sets a IntVector3 corresponding to the (Z, X, W) components of this IntVector4.
	/// </summary>
	public IntVector3 ZXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector3(Z, X, W);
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
	/// Gets or sets a IntVector3 corresponding to the (Z, Y, X) components of this IntVector4.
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
	/// Gets a IntVector3 corresponding to the (Z, Y, Y) components of this IntVector4.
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
	/// Gets a IntVector3 corresponding to the (Z, Y, Z) components of this IntVector4.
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
	/// Gets or sets a IntVector3 corresponding to the (Z, Y, W) components of this IntVector4.
	/// </summary>
	public IntVector3 ZYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector3(Z, Y, W);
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
	/// Gets a IntVector3 corresponding to the (Z, Z, X) components of this IntVector4.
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
	/// Gets a IntVector3 corresponding to the (Z, Z, Y) components of this IntVector4.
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
	/// Gets a IntVector3 corresponding to the (Z, Z, Z) components of this IntVector4.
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
	/// Gets a IntVector3 corresponding to the (Z, Z, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector3 ZZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(Z, Z, W);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector3 corresponding to the (Z, W, X) components of this IntVector4.
	/// </summary>
	public IntVector3 ZWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector3(Z, W, X);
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
	/// Gets or sets a IntVector3 corresponding to the (Z, W, Y) components of this IntVector4.
	/// </summary>
	public IntVector3 ZWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector3(Z, W, Y);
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
	/// Gets a IntVector3 corresponding to the (Z, W, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector3 ZWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(Z, W, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector3 corresponding to the (Z, W, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector3 ZWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(Z, W, W);
		}
	}

	/// <summary>
	/// Gets a IntVector3 corresponding to the (W, X, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector3 WXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(W, X, X);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector3 corresponding to the (W, X, Y) components of this IntVector4.
	/// </summary>
	public IntVector3 WXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector3(W, X, Y);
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
	/// Gets or sets a IntVector3 corresponding to the (W, X, Z) components of this IntVector4.
	/// </summary>
	public IntVector3 WXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector3(W, X, Z);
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
	/// Gets a IntVector3 corresponding to the (W, X, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector3 WXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(W, X, W);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector3 corresponding to the (W, Y, X) components of this IntVector4.
	/// </summary>
	public IntVector3 WYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector3(W, Y, X);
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
	/// Gets a IntVector3 corresponding to the (W, Y, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector3 WYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(W, Y, Y);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector3 corresponding to the (W, Y, Z) components of this IntVector4.
	/// </summary>
	public IntVector3 WYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector3(W, Y, Z);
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
	/// Gets a IntVector3 corresponding to the (W, Y, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector3 WYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(W, Y, W);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector3 corresponding to the (W, Z, X) components of this IntVector4.
	/// </summary>
	public IntVector3 WZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector3(W, Z, X);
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
	/// Gets or sets a IntVector3 corresponding to the (W, Z, Y) components of this IntVector4.
	/// </summary>
	public IntVector3 WZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector3(W, Z, Y);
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
	/// Gets a IntVector3 corresponding to the (W, Z, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector3 WZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(W, Z, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector3 corresponding to the (W, Z, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector3 WZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(W, Z, W);
		}
	}

	/// <summary>
	/// Gets a IntVector3 corresponding to the (W, W, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector3 WWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(W, W, X);
		}
	}

	/// <summary>
	/// Gets a IntVector3 corresponding to the (W, W, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector3 WWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(W, W, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector3 corresponding to the (W, W, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector3 WWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(W, W, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector3 corresponding to the (W, W, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector3 WWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector3(W, W, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, X, X, X) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (X, X, X, Y) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (X, X, X, Z) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (X, X, X, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XXXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, X, X, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, X, Y, X) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (X, X, Y, Y) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (X, X, Y, Z) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (X, X, Y, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XXYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, X, Y, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, X, Z, X) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (X, X, Z, Y) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (X, X, Z, Z) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (X, X, Z, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XXZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, X, Z, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, X, W, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XXWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, X, W, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, X, W, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XXWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, X, W, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, X, W, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XXWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, X, W, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, X, W, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XXWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, X, W, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, Y, X, X) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (X, Y, X, Y) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (X, Y, X, Z) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (X, Y, X, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XYXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, Y, X, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, Y, Y, X) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (X, Y, Y, Y) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (X, Y, Y, Z) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (X, Y, Y, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XYYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, Y, Y, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, Y, Z, X) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (X, Y, Z, Y) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (X, Y, Z, Z) components of this IntVector4.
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
	/// Gets or sets a IntVector4 corresponding to the (X, Y, Z, W) components of this IntVector4.
	/// </summary>
	public IntVector4 XYZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector4(X, Y, Z, W);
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
	/// Gets a IntVector4 corresponding to the (X, Y, W, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XYWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, Y, W, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, Y, W, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XYWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, Y, W, Y);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector4 corresponding to the (X, Y, W, Z) components of this IntVector4.
	/// </summary>
	public IntVector4 XYWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector4(X, Y, W, Z);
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
	/// Gets a IntVector4 corresponding to the (X, Y, W, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XYWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, Y, W, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, Z, X, X) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (X, Z, X, Y) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (X, Z, X, Z) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (X, Z, X, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XZXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, Z, X, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, Z, Y, X) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (X, Z, Y, Y) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (X, Z, Y, Z) components of this IntVector4.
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
	/// Gets or sets a IntVector4 corresponding to the (X, Z, Y, W) components of this IntVector4.
	/// </summary>
	public IntVector4 XZYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector4(X, Z, Y, W);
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
	/// Gets a IntVector4 corresponding to the (X, Z, Z, X) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (X, Z, Z, Y) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (X, Z, Z, Z) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (X, Z, Z, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XZZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, Z, Z, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, Z, W, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XZWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, Z, W, X);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector4 corresponding to the (X, Z, W, Y) components of this IntVector4.
	/// </summary>
	public IntVector4 XZWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector4(X, Z, W, Y);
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
	/// Gets a IntVector4 corresponding to the (X, Z, W, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XZWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, Z, W, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, Z, W, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XZWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, Z, W, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, W, X, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XWXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, W, X, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, W, X, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XWXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, W, X, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, W, X, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XWXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, W, X, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, W, X, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XWXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, W, X, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, W, Y, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XWYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, W, Y, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, W, Y, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XWYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, W, Y, Y);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector4 corresponding to the (X, W, Y, Z) components of this IntVector4.
	/// </summary>
	public IntVector4 XWYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector4(X, W, Y, Z);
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
	/// Gets a IntVector4 corresponding to the (X, W, Y, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XWYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, W, Y, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, W, Z, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XWZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, W, Z, X);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector4 corresponding to the (X, W, Z, Y) components of this IntVector4.
	/// </summary>
	public IntVector4 XWZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector4(X, W, Z, Y);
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
	/// Gets a IntVector4 corresponding to the (X, W, Z, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XWZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, W, Z, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, W, Z, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XWZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, W, Z, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, W, W, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XWWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, W, W, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, W, W, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XWWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, W, W, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, W, W, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XWWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, W, W, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (X, W, W, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 XWWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(X, W, W, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, X, X, X) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Y, X, X, Y) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Y, X, X, Z) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Y, X, X, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YXXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, X, X, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, X, Y, X) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Y, X, Y, Y) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Y, X, Y, Z) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Y, X, Y, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YXYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, X, Y, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, X, Z, X) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Y, X, Z, Y) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Y, X, Z, Z) components of this IntVector4.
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
	/// Gets or sets a IntVector4 corresponding to the (Y, X, Z, W) components of this IntVector4.
	/// </summary>
	public IntVector4 YXZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector4(Y, X, Z, W);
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
	/// Gets a IntVector4 corresponding to the (Y, X, W, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YXWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, X, W, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, X, W, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YXWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, X, W, Y);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector4 corresponding to the (Y, X, W, Z) components of this IntVector4.
	/// </summary>
	public IntVector4 YXWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector4(Y, X, W, Z);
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
	/// Gets a IntVector4 corresponding to the (Y, X, W, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YXWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, X, W, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, Y, X, X) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Y, Y, X, Y) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Y, Y, X, Z) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Y, Y, X, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YYXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, Y, X, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, Y, Y, X) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Y, Y, Y, Y) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Y, Y, Y, Z) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Y, Y, Y, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YYYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, Y, Y, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, Y, Z, X) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Y, Y, Z, Y) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Y, Y, Z, Z) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Y, Y, Z, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YYZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, Y, Z, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, Y, W, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YYWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, Y, W, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, Y, W, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YYWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, Y, W, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, Y, W, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YYWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, Y, W, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, Y, W, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YYWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, Y, W, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, Z, X, X) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Y, Z, X, Y) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Y, Z, X, Z) components of this IntVector4.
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
	/// Gets or sets a IntVector4 corresponding to the (Y, Z, X, W) components of this IntVector4.
	/// </summary>
	public IntVector4 YZXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector4(Y, Z, X, W);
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
	/// Gets a IntVector4 corresponding to the (Y, Z, Y, X) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Y, Z, Y, Y) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Y, Z, Y, Z) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Y, Z, Y, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YZYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, Z, Y, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, Z, Z, X) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Y, Z, Z, Y) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Y, Z, Z, Z) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Y, Z, Z, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YZZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, Z, Z, W);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector4 corresponding to the (Y, Z, W, X) components of this IntVector4.
	/// </summary>
	public IntVector4 YZWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector4(Y, Z, W, X);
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
	/// Gets a IntVector4 corresponding to the (Y, Z, W, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YZWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, Z, W, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, Z, W, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YZWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, Z, W, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, Z, W, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YZWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, Z, W, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, W, X, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YWXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, W, X, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, W, X, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YWXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, W, X, Y);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector4 corresponding to the (Y, W, X, Z) components of this IntVector4.
	/// </summary>
	public IntVector4 YWXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector4(Y, W, X, Z);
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
	/// Gets a IntVector4 corresponding to the (Y, W, X, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YWXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, W, X, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, W, Y, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YWYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, W, Y, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, W, Y, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YWYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, W, Y, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, W, Y, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YWYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, W, Y, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, W, Y, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YWYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, W, Y, W);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector4 corresponding to the (Y, W, Z, X) components of this IntVector4.
	/// </summary>
	public IntVector4 YWZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector4(Y, W, Z, X);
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
	/// Gets a IntVector4 corresponding to the (Y, W, Z, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YWZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, W, Z, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, W, Z, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YWZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, W, Z, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, W, Z, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YWZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, W, Z, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, W, W, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YWWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, W, W, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, W, W, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YWWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, W, W, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, W, W, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YWWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, W, W, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Y, W, W, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 YWWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Y, W, W, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, X, X, X) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Z, X, X, Y) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Z, X, X, Z) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Z, X, X, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZXXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, X, X, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, X, Y, X) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Z, X, Y, Y) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Z, X, Y, Z) components of this IntVector4.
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
	/// Gets or sets a IntVector4 corresponding to the (Z, X, Y, W) components of this IntVector4.
	/// </summary>
	public IntVector4 ZXYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector4(Z, X, Y, W);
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
	/// Gets a IntVector4 corresponding to the (Z, X, Z, X) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Z, X, Z, Y) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Z, X, Z, Z) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Z, X, Z, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZXZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, X, Z, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, X, W, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZXWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, X, W, X);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector4 corresponding to the (Z, X, W, Y) components of this IntVector4.
	/// </summary>
	public IntVector4 ZXWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector4(Z, X, W, Y);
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
	/// Gets a IntVector4 corresponding to the (Z, X, W, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZXWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, X, W, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, X, W, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZXWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, X, W, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, Y, X, X) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Z, Y, X, Y) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Z, Y, X, Z) components of this IntVector4.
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
	/// Gets or sets a IntVector4 corresponding to the (Z, Y, X, W) components of this IntVector4.
	/// </summary>
	public IntVector4 ZYXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector4(Z, Y, X, W);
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
	/// Gets a IntVector4 corresponding to the (Z, Y, Y, X) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Z, Y, Y, Y) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Z, Y, Y, Z) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Z, Y, Y, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZYYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, Y, Y, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, Y, Z, X) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Z, Y, Z, Y) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Z, Y, Z, Z) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Z, Y, Z, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZYZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, Y, Z, W);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector4 corresponding to the (Z, Y, W, X) components of this IntVector4.
	/// </summary>
	public IntVector4 ZYWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector4(Z, Y, W, X);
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
	/// Gets a IntVector4 corresponding to the (Z, Y, W, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZYWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, Y, W, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, Y, W, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZYWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, Y, W, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, Y, W, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZYWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, Y, W, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, Z, X, X) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Z, Z, X, Y) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Z, Z, X, Z) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Z, Z, X, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZZXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, Z, X, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, Z, Y, X) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Z, Z, Y, Y) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Z, Z, Y, Z) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Z, Z, Y, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZZYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, Z, Y, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, Z, Z, X) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Z, Z, Z, Y) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Z, Z, Z, Z) components of this IntVector4.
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
	/// Gets a IntVector4 corresponding to the (Z, Z, Z, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZZZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, Z, Z, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, Z, W, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZZWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, Z, W, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, Z, W, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZZWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, Z, W, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, Z, W, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZZWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, Z, W, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, Z, W, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZZWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, Z, W, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, W, X, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZWXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, W, X, X);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector4 corresponding to the (Z, W, X, Y) components of this IntVector4.
	/// </summary>
	public IntVector4 ZWXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector4(Z, W, X, Y);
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
	/// Gets a IntVector4 corresponding to the (Z, W, X, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZWXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, W, X, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, W, X, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZWXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, W, X, W);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector4 corresponding to the (Z, W, Y, X) components of this IntVector4.
	/// </summary>
	public IntVector4 ZWYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector4(Z, W, Y, X);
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
	/// Gets a IntVector4 corresponding to the (Z, W, Y, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZWYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, W, Y, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, W, Y, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZWYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, W, Y, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, W, Y, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZWYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, W, Y, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, W, Z, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZWZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, W, Z, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, W, Z, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZWZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, W, Z, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, W, Z, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZWZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, W, Z, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, W, Z, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZWZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, W, Z, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, W, W, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZWWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, W, W, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, W, W, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZWWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, W, W, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, W, W, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZWWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, W, W, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (Z, W, W, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 ZWWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(Z, W, W, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, X, X, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WXXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, X, X, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, X, X, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WXXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, X, X, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, X, X, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WXXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, X, X, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, X, X, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WXXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, X, X, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, X, Y, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WXYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, X, Y, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, X, Y, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WXYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, X, Y, Y);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector4 corresponding to the (W, X, Y, Z) components of this IntVector4.
	/// </summary>
	public IntVector4 WXYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector4(W, X, Y, Z);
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
	/// Gets a IntVector4 corresponding to the (W, X, Y, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WXYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, X, Y, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, X, Z, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WXZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, X, Z, X);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector4 corresponding to the (W, X, Z, Y) components of this IntVector4.
	/// </summary>
	public IntVector4 WXZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector4(W, X, Z, Y);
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
	/// Gets a IntVector4 corresponding to the (W, X, Z, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WXZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, X, Z, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, X, Z, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WXZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, X, Z, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, X, W, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WXWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, X, W, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, X, W, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WXWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, X, W, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, X, W, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WXWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, X, W, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, X, W, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WXWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, X, W, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, Y, X, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WYXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, Y, X, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, Y, X, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WYXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, Y, X, Y);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector4 corresponding to the (W, Y, X, Z) components of this IntVector4.
	/// </summary>
	public IntVector4 WYXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector4(W, Y, X, Z);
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
	/// Gets a IntVector4 corresponding to the (W, Y, X, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WYXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, Y, X, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, Y, Y, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WYYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, Y, Y, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, Y, Y, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WYYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, Y, Y, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, Y, Y, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WYYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, Y, Y, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, Y, Y, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WYYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, Y, Y, W);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector4 corresponding to the (W, Y, Z, X) components of this IntVector4.
	/// </summary>
	public IntVector4 WYZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector4(W, Y, Z, X);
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
	/// Gets a IntVector4 corresponding to the (W, Y, Z, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WYZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, Y, Z, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, Y, Z, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WYZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, Y, Z, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, Y, Z, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WYZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, Y, Z, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, Y, W, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WYWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, Y, W, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, Y, W, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WYWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, Y, W, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, Y, W, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WYWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, Y, W, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, Y, W, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WYWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, Y, W, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, Z, X, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WZXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, Z, X, X);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector4 corresponding to the (W, Z, X, Y) components of this IntVector4.
	/// </summary>
	public IntVector4 WZXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector4(W, Z, X, Y);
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
	/// Gets a IntVector4 corresponding to the (W, Z, X, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WZXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, Z, X, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, Z, X, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WZXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, Z, X, W);
		}
	}

	/// <summary>
	/// Gets or sets a IntVector4 corresponding to the (W, Z, Y, X) components of this IntVector4.
	/// </summary>
	public IntVector4 WZYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntVector4(W, Z, Y, X);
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
	/// Gets a IntVector4 corresponding to the (W, Z, Y, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WZYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, Z, Y, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, Z, Y, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WZYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, Z, Y, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, Z, Y, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WZYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, Z, Y, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, Z, Z, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WZZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, Z, Z, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, Z, Z, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WZZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, Z, Z, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, Z, Z, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WZZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, Z, Z, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, Z, Z, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WZZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, Z, Z, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, Z, W, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WZWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, Z, W, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, Z, W, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WZWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, Z, W, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, Z, W, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WZWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, Z, W, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, Z, W, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WZWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, Z, W, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, W, X, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WWXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, W, X, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, W, X, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WWXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, W, X, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, W, X, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WWXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, W, X, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, W, X, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WWXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, W, X, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, W, Y, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WWYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, W, Y, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, W, Y, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WWYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, W, Y, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, W, Y, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WWYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, W, Y, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, W, Y, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WWYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, W, Y, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, W, Z, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WWZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, W, Z, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, W, Z, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WWZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, W, Z, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, W, Z, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WWZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, W, Z, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, W, Z, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WWZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, W, Z, W);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, W, W, X) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WWWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, W, W, X);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, W, W, Y) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WWWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, W, W, Y);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, W, W, Z) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WWWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, W, W, Z);
		}
	}

	/// <summary>
	/// Gets a IntVector4 corresponding to the (W, W, W, W) components of this IntVector4.
	/// </summary>
	public readonly IntVector4 WWWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntVector4(W, W, W, W);
		}
	}

	/// <summary>
	/// Creates a new IntVector4 from the specified x, y, z, and w values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public IntVector4(int x, int y, int z, int w)
	{
		X = x;
		Y = y;
		Z = z;
		W = w;
	}

	/// <summary>
	/// Creates a new IntVector4 with all X, Y, Z, and W components initialized to the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public IntVector4(int xyzw)
	{
		X = xyzw;
		Y = xyzw;
		Z = xyzw;
		W = xyzw;
	}

	/// <summary>
	/// Creates a new IntVector4 from the specified IntVector2, z, and w values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public IntVector4(in IntVector2 xy, int z, int w)
	{
		X = xy.X;
		Y = xy.Y;
		Z = z;
		W = w;
	}

	/// <summary>
	/// Creates a new IntVector4 from the specified x, IntVector2, and w values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public IntVector4(int x, in IntVector2 yz, int w)
	{
		X = x;
		Y = yz.X;
		Z = yz.Y;
		W = w;
	}

	/// <summary>
	/// Creates a new IntVector4 from the specified x, y, and IntVector2values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public IntVector4(int x, int y, in IntVector2 zw)
	{
		X = x;
		Y = y;
		Z = zw.X;
		W = zw.Y;
	}

	/// <summary>
	/// Creates a new IntVector4 from the specified IntVector3 and w values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public IntVector4(in IntVector3 xyz, int w)
	{
		X = xyz.X;
		Y = xyz.Y;
		Z = xyz.X;
		W = w;
	}

	/// <summary>
	/// Creates a new IntVector4 from the specified x and IntVector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public IntVector4(int x, in IntVector3 yzw)
	{
		X = x;
		Y = yzw.X;
		Z = yzw.Y;
		W = yzw.Z;
	}

	/// <summary>
	/// Creates a new IntVector4 from the specified IntVector2 values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public IntVector4(in IntVector3 xy, in IntVector2 zw)
	{
		X = xy.X;
		Y = xy.Y;
		Z = zw.X;
		W = zw.Y;
	}

	/// <summary>
	/// Deconstructs this IntVector3 into its component values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly void Deconstruct(out int x, out int y, out int z, out int w)
	{
		x = X;
		y = Y;
		z = Z;
		w = W;
	}

	/// <summary>
	/// Returns whether this IntVector4 is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is IntVector4 iv)
		{
			return Equals(in iv);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this IntVector4 is equal to the specified IntVector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Equals(in IntVector4 v)
	{
		if (X.Equals(v.X) && Y.Equals(v.Y) && Z.Equals(v.Z))
		{
			return W.Equals(v.W);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this IntVector4 is equal to the specified IntVector4.
	/// </summary>
	bool IEquatable<IntVector4>.Equals(IntVector4 other)
	{
		return Equals(in other);
	}

	/// <summary>
	/// Compares this IntVector4 to the specified object.
	/// </summary>
	readonly int IComparable.CompareTo(object? obj)
	{
		return CompareTo((IntVector4)obj);
	}

	/// <summary>
	/// Compares this IntVector4 to the specified IntVector4.
	/// </summary>
	public readonly int CompareTo(in IntVector4 v)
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
	/// Compares this IntVector4 to the specified IntVector4.
	/// </summary>
	int IComparable<IntVector4>.CompareTo(IntVector4 other)
	{
		return CompareTo(in other);
	}

	/// <summary>
	/// Returns the hash code for this IntVector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override readonly int GetHashCode()
	{
		int hash = 17;
		hash = hash * 23 + X.GetHashCode();
		hash = hash * 23 + Y.GetHashCode();
		hash = hash * 23 + Z.GetHashCode();
		return hash * 23 + W.GetHashCode();
	}

	/// <summary>
	/// Returns the result of this IntVector4 reflected about the specified normal.
	/// </summary>
	public readonly IntVector4 Reflect(in IntVector4 normal)
	{
		int dot = Dot(in normal);
		return new IntVector4(X - 2 * dot * normal.X, Y - 2 * dot * normal.Y, Z - 2 * dot * normal.Z, W - 2 * dot * normal.W);
	}

	/// <summary>
	/// Returns the dot product of this IntVector4 and the specified IntVector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly int Dot(in IntVector4 v)
	{
		return X * v.X + Y * v.Y + Z * v.Z + W * v.W;
	}

	/// <summary>
	/// Returns the "manhattan" distance from this point IntVector4 to the specified point IntVector4,
	/// which is the distance travelled if you could only move along the axes and not diagonally.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly int ManhattanDistanceTo(in IntVector4 v)
	{
		return Mathx.Abs(X - v.X) + Mathx.Abs(Y - v.Y) + Mathx.Abs(Z - v.Z) + Mathx.Abs(W - v.W);
	}

	/// <summary>
	/// Returns the string representation of this IntVector4.
	/// </summary>
	public override readonly string ToString()
	{
		return $"{{X={X}, Y={Y}, Z={Z}, W={W}}}";
	}

	/// <summary>
	/// Returns the string representation of this IntVector4 using the specified formatting.
	/// </summary>
	public readonly string ToString(string format)
	{
		return $"{{X={X.ToString(format)}, Y={Y.ToString(format)}, Z={Z.ToString(format)}, W={W.ToString(format)}}}";
	}

	/// <summary>
	/// Returns the string representation of this IntVector4.
	/// </summary>
	public readonly string ToString(IFormatProvider provider)
	{
		return $"{{X={X.ToString(provider)}, Y={Y.ToString(provider)}, Z={Z.ToString(provider)}, W={W.ToString(provider)}}}";
	}

	/// <summary>
	/// Returns the string representation of this IntVector4 using the specified formatting.
	/// </summary>
	public readonly string ToString(string? format, IFormatProvider? provider)
	{
		return $"{{X={X.ToString(format, provider)}, Y={Y.ToString(format, provider)}, Z={Z.ToString(format, provider)}, W={W.ToString(format, provider)}}}";
	}

	/// <summary>
	/// Writes this IntVector4 to the specified ObjectText node.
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
			X = s.ReadFromPath<int>(g, "X", ReadFlags.None, null, member);
			Y = s.ReadFromPath<int>(g, "Y", ReadFlags.None, null, member);
			Z = s.ReadFromPath<int>(g, "Z", ReadFlags.None, null, member);
			W = s.ReadFromPath<int>(g, "W", ReadFlags.None, null, member);
			return;
		}
		if (source is OTListNode l)
		{
			X = s.ReadFromPath<int>(l, "0", ReadFlags.None, null, member);
			Y = s.ReadFromPath<int>(l, "1", ReadFlags.None, null, member);
			Z = s.ReadFromPath<int>(l, "2", ReadFlags.None, null, member);
			W = s.ReadFromPath<int>(l, "3", ReadFlags.None, null, member);
			return;
		}
		throw new DeserializeException("Cannot deserialize an IntVector4 from the node at path " + source.PathAndPosWithFile + ".");
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<BinarySerializer, BinaryReader>.ReadContentFrom(BinarySerializer s, BinaryReader source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		X = source.ReadInt32();
		Y = source.ReadInt32();
		Z = source.ReadInt32();
		W = source.ReadInt32();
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
		W = reader.ReadInt32();
	}

	/// <summary>
	/// Returns an IntVector4 where each component is the minimum of the corresponding components in the specified vectors.
	/// </summary>
	public static IntVector4 Min(in IntVector4 a, in IntVector4 b)
	{
		return new IntVector4(Mathx.Min(a.X, b.X), Mathx.Min(a.Y, b.Y), Mathx.Min(a.Z, b.Z), Mathx.Min(a.W, b.W));
	}

	/// <summary>
	/// Returns an IntVector4 where each component is the maximum of the corresponding components in the specified vectors.
	/// </summary>
	public static IntVector4 Max(in IntVector4 a, in IntVector4 b)
	{
		return new IntVector4(Mathx.Max(a.X, b.X), Mathx.Max(a.Y, b.Y), Mathx.Max(a.Z, b.Z), Mathx.Max(a.W, b.W));
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector4 Lerp(in IntVector4 from, in IntVector4 to, double t)
	{
		t = Mathx.Min(Mathx.Max(t, 0.0), 1.0);
		return new IntVector4(from.X + (int)((double)(to.X - from.X) * t), from.Y + (int)((double)(to.Y - from.Y) * t), from.Z + (int)((double)(to.Z - from.Z) * t), from.W + (int)((double)(to.W - from.W) * t));
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector4 UnclampedLerp(in IntVector4 from, in IntVector4 to, float t)
	{
		return new IntVector4(from.X + (int)((float)(to.X - from.X) * t), from.Y + (int)((float)(to.Y - from.Y) * t), from.Z + (int)((float)(to.Z - from.Z) * t), from.W + (int)((float)(to.W - from.W) * t));
	}

	/// <summary>
	/// Returns an IntVector4 created by rounding the specified Vector4 to the nearest whole numbers.
	/// </summary>
	public static IntVector4 FromRounded(Vector4 v)
	{
		return new IntVector4((int)Mathx.Round(v.X), (int)Mathx.Round(v.Y), (int)Mathx.Round(v.Z), (int)Mathx.Round(v.W));
	}

	/// <summary>
	/// Returns whether the specified IntVector4s are equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator ==(in IntVector4 v1, in IntVector4 v2)
	{
		if (v1.X == v2.X && v1.Y == v2.Y && v1.Z == v2.Z)
		{
			return v1.W == v2.W;
		}
		return false;
	}

	static bool IEqualityOperators<IntVector4, IntVector4, bool>.operator ==(IntVector4 left, IntVector4 right)
	{
		return left == right;
	}

	/// <summary>
	/// Returns whether the specified IntVector4s are not equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator !=(in IntVector4 v1, in IntVector4 v2)
	{
		if (v1.X == v2.X && v1.Y == v2.Y && v1.Z == v2.Z)
		{
			return v1.W != v2.W;
		}
		return true;
	}

	static bool IEqualityOperators<IntVector4, IntVector4, bool>.operator !=(IntVector4 left, IntVector4 right)
	{
		return left != right;
	}

	/// <summary>
	/// Returns the summation of the specified IntVector4s.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector4 operator +(in IntVector4 v1, in IntVector4 v2)
	{
		return new IntVector4(v1.X + v2.X, v1.Y + v2.Y, v1.Z + v2.Z, v1.W + v2.W);
	}

	static IntVector4 IAdditionOperators<IntVector4, IntVector4, IntVector4>.operator +(IntVector4 left, IntVector4 right)
	{
		return left + right;
	}

	/// <summary>
	/// Adds the specified IntVector4 to this IntVector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator +=(in IntVector4 v)
	{
		X += v.X;
		Y += v.Y;
		Z += v.Z;
		W += v.W;
	}

	/// <summary>
	/// Returns the subtraction of v2 from v1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector4 operator -(in IntVector4 v1, in IntVector4 v2)
	{
		return new IntVector4(v1.X - v2.X, v1.Y - v2.Y, v1.Z - v2.Z, v1.W - v2.W);
	}

	static IntVector4 ISubtractionOperators<IntVector4, IntVector4, IntVector4>.operator -(IntVector4 left, IntVector4 right)
	{
		return left - right;
	}

	/// <summary>
	/// Subtracts the specified IntVector4 from this IntVector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator -=(in IntVector4 v)
	{
		X -= v.X;
		Y -= v.Y;
		Z -= v.Z;
		W -= v.W;
	}

	/// <summary>
	/// Returns the negation of the specified IntVector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector4 operator -(in IntVector4 v)
	{
		return new IntVector4(-v.X, -v.Y, -v.Z, -v.W);
	}

	static IntVector4 IUnaryNegationOperators<IntVector4, IntVector4>.operator -(IntVector4 value)
	{
		return -value;
	}

	/// <summary>
	/// Returns the component-wise multiplication of the specified IntVector4s.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector4 operator *(in IntVector4 v1, in IntVector4 v2)
	{
		return new IntVector4(v1.X * v2.X, v1.Y * v2.Y, v1.Z * v2.Z, v1.W * v2.W);
	}

	static IntVector4 IMultiplyOperators<IntVector4, IntVector4, IntVector4>.operator *(IntVector4 left, IntVector4 right)
	{
		return left * right;
	}

	/// <summary>
	/// Multiplies this IntVector4 by the specified IntVector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator *=(in IntVector4 v)
	{
		X *= v.X;
		Y *= v.Y;
		Z *= v.Z;
		W *= v.W;
	}

	/// <summary>
	/// Returns the component-wise division of the numerator IntVector4 by the denominator IntVector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector4 operator /(in IntVector4 numerator, in IntVector4 denominator)
	{
		return new IntVector4(numerator.X / denominator.X, numerator.Y / denominator.Y, numerator.Z / denominator.Z, numerator.W / denominator.W);
	}

	static IntVector4 IDivisionOperators<IntVector4, IntVector4, IntVector4>.operator /(IntVector4 left, IntVector4 right)
	{
		return left / right;
	}

	/// <summary>
	/// Divides this IntVector4 by the specified IntVector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator /=(in IntVector4 v)
	{
		X /= v.X;
		Y /= v.Y;
		Z /= v.Z;
		W /= v.W;
	}

	/// <summary>
	/// Returns the component-wise modulus of the numerator IntVector4 by the denominator IntVector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector4 operator %(in IntVector4 numerator, in IntVector4 denominator)
	{
		return new IntVector4(numerator.X % denominator.X, numerator.Y % denominator.Y, numerator.Z % denominator.Z, numerator.W % denominator.W);
	}

	static IntVector4 IModulusOperators<IntVector4, IntVector4, IntVector4>.operator %(IntVector4 left, IntVector4 right)
	{
		return left % right;
	}

	/// <summary>
	/// Modulates this IntVector4 by the specified IntVector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator %=(in IntVector4 v)
	{
		X %= v.X;
		Y %= v.Y;
		Z %= v.Z;
		W %= v.W;
	}

	/// <summary>
	/// Returns the component-wise multiplication of the specified IntVector4 and factor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector4 operator *(in IntVector4 v, int factor)
	{
		return new IntVector4(v.X * factor, v.Y * factor, v.Z * factor, v.W * factor);
	}

	static IntVector4 IMultiplyOperators<IntVector4, int, IntVector4>.operator *(IntVector4 left, int right)
	{
		return left * right;
	}

	/// <summary>
	/// Multiplies this IntVector4 by the specified factor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator *=(int f)
	{
		X *= f;
		Y *= f;
		Z *= f;
		W *= f;
	}

	/// <summary>
	/// Returns the component-wise multiplication of the specified factor and IntVector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector4 operator *(int factor, in IntVector4 v)
	{
		return new IntVector4(factor * v.X, factor * v.Y, factor * v.Z, factor * v.W);
	}

	/// <summary>
	/// Returns the component-wise division of the specified IntVector4 numerator by the specified denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector4 operator /(in IntVector4 numerator, int denominator)
	{
		return new IntVector4(numerator.X / denominator, numerator.Y / denominator, numerator.Z / denominator, numerator.W / denominator);
	}

	static IntVector4 IDivisionOperators<IntVector4, int, IntVector4>.operator /(IntVector4 left, int right)
	{
		return left / right;
	}

	/// <summary>
	/// Divides this IntVector4 by the specified denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator /=(int f)
	{
		X /= f;
		Y /= f;
		Z /= f;
		W /= f;
	}

	/// <summary>
	/// Returns the component-wise division of the specified numerator by the specified IntVector4 denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector4 operator /(int numerator, in IntVector4 denominator)
	{
		return new IntVector4(numerator / denominator.X, numerator / denominator.Y, numerator / denominator.Z, numerator / denominator.W);
	}

	/// <summary>
	/// Returns the component-wise modulus of the specified IntVector4 numerator by the specified denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector4 operator %(in IntVector4 numerator, int denominator)
	{
		return new IntVector4(numerator.X % denominator, numerator.Y % denominator, numerator.Z % denominator, numerator.W % denominator);
	}

	static IntVector4 IModulusOperators<IntVector4, int, IntVector4>.operator %(IntVector4 left, int right)
	{
		return left % right;
	}

	/// <summary>
	/// Modulates this IntVector4 by the specified denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator %=(int f)
	{
		X %= f;
		Y %= f;
		Z %= f;
		W %= f;
	}

	/// <summary>
	/// Returns the component-wise modulus of the specified numerator by the specified IntVector4 denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector4 operator %(int numerator, in IntVector4 denominator)
	{
		return new IntVector4(numerator % denominator.X, numerator % denominator.Y, numerator % denominator.Z, numerator % denominator.W);
	}

	/// <summary>
	/// Explicitly converts an IntVector4 to an IntVector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator IntVector2(in IntVector4 v)
	{
		return new IntVector2(v.X, v.Y);
	}

	/// <summary>
	/// Implicitly converts an IntVector2 to an IntVector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator IntVector4(in IntVector2 v)
	{
		return new IntVector4(v.X, v.Y, 0, 0);
	}

	/// <summary>
	/// Explicitly converts an IntVector4 to an IntVector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator IntVector3(in IntVector4 v)
	{
		return new IntVector3(v.X, v.Y, v.Z);
	}

	/// <summary>
	/// Implicitly converts an IntVector3 to an IntVector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator IntVector4(in IntVector3 v)
	{
		return new IntVector4(v.X, v.Y, v.Z, 0);
	}

	/// <summary>
	/// Implicitly converts an IntVector4 to a Vector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Vector4(in IntVector4 v)
	{
		return new Vector4(v.X, v.Y, v.Z, v.W);
	}

	/// <summary>
	/// Explicitly converts a Vector4 to an IntVector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator IntVector4(in Vector4 v)
	{
		return new IntVector4((int)v.X, (int)v.Y, (int)v.Z, (int)v.W);
	}

	/// <summary>
	/// Implicitly converts an IntVector4 to a tuple.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator (int X, int Y, int Z, int W)(in IntVector4 v)
	{
		return (X: v.X, Y: v.Y, Z: v.Z, W: v.W);
	}

	/// <summary>
	/// Implicitly converts a tuple to an IntVector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator IntVector4(in (int X, int Y, int Z, int W) tuple)
	{
		return new IntVector4(tuple.X, tuple.Y, tuple.Z, tuple.W);
	}

	/// <summary>
	/// Implicitly converts an IntVector4 to a TVector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator TVector4<int>(in IntVector4 v)
	{
		return new TVector4<int>(v.X, v.Y, v.Z, v.W);
	}

	/// <summary>
	/// Implicitly converts a TVector4 to an IntVector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator IntVector4(in TVector4<int> v)
	{
		return new IntVector4(v.X, v.Y, v.Z, v.W);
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
				gui.Int32EditField(ref X);
			}
			using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
			{
				gui.Label("Y:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
				gui.Int32EditField(ref Y);
			}
		}
		using (gui.LayoutRegion(LayoutAlgorithms.StretchLeftToRight, QuickWidgetModifiers.WidgetPadding(0f, 0f), EditorHelpers.ReadOnly(flags)))
		{
			using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
			{
				gui.Label("Z:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
				gui.Int32EditField(ref Z);
			}
			using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
			{
				gui.Label("W:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
				gui.Int32EditField(ref W);
			}
		}
		return this;
	}
}
