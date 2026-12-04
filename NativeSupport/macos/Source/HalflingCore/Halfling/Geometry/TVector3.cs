using System.Reflection;
using System.Runtime.CompilerServices;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.ObjectText;
using Halfling.SourceGenerators;

namespace Halfling.Geometry;

/// <summary>
/// Stores a vector of three values of generic type.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[GenerateSwizzles(new string[] { "X", "Y", "Z" }, "TVector2<T>", new string[] { "X", "Y" })]
[GenerateSwizzles(new string[] { "X", "Y", "Z" }, "TVector3<T>", new string[] { "X", "Y", "Z" })]
[GenerateSwizzles(new string[] { "X", "Y", "Z" }, "TVector4<T>", new string[] { "X", "Y", "Z", "W" })]
public record struct TVector3<T>(T X, T Y, T Z) : IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>
{
	[Serialize(InheritMember = true)]
	[PortableHash]
	public T X;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public T Y;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public T Z;

	/// <summary>
	/// Gets a TVector2&lt;T&gt; corresponding to the (X, X) components of this TVector3.
	/// </summary>
	public readonly TVector2<T> XX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector2<T>(X, X);
		}
	}

	/// <summary>
	/// Gets or sets a TVector2&lt;T&gt; corresponding to the (X, Y) components of this TVector3.
	/// </summary>
	public TVector2<T> XY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector2<T>(X, Y);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			X = value.X;
			Y = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a TVector2&lt;T&gt; corresponding to the (X, Z) components of this TVector3.
	/// </summary>
	public TVector2<T> XZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector2<T>(X, Z);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			X = value.X;
			Z = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a TVector2&lt;T&gt; corresponding to the (Y, X) components of this TVector3.
	/// </summary>
	public TVector2<T> YX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector2<T>(Y, X);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Y = value.X;
			X = value.Y;
		}
	}

	/// <summary>
	/// Gets a TVector2&lt;T&gt; corresponding to the (Y, Y) components of this TVector3.
	/// </summary>
	public readonly TVector2<T> YY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector2<T>(Y, Y);
		}
	}

	/// <summary>
	/// Gets or sets a TVector2&lt;T&gt; corresponding to the (Y, Z) components of this TVector3.
	/// </summary>
	public TVector2<T> YZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector2<T>(Y, Z);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Y = value.X;
			Z = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a TVector2&lt;T&gt; corresponding to the (Z, X) components of this TVector3.
	/// </summary>
	public TVector2<T> ZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector2<T>(Z, X);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Z = value.X;
			X = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a TVector2&lt;T&gt; corresponding to the (Z, Y) components of this TVector3.
	/// </summary>
	public TVector2<T> ZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector2<T>(Z, Y);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Z = value.X;
			Y = value.Y;
		}
	}

	/// <summary>
	/// Gets a TVector2&lt;T&gt; corresponding to the (Z, Z) components of this TVector3.
	/// </summary>
	public readonly TVector2<T> ZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector2<T>(Z, Z);
		}
	}

	/// <summary>
	/// Gets a TVector3&lt;T&gt; corresponding to the (X, X, X) components of this TVector3.
	/// </summary>
	public readonly TVector3<T> XXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(X, X, X);
		}
	}

	/// <summary>
	/// Gets a TVector3&lt;T&gt; corresponding to the (X, X, Y) components of this TVector3.
	/// </summary>
	public readonly TVector3<T> XXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(X, X, Y);
		}
	}

	/// <summary>
	/// Gets a TVector3&lt;T&gt; corresponding to the (X, X, Z) components of this TVector3.
	/// </summary>
	public readonly TVector3<T> XXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(X, X, Z);
		}
	}

	/// <summary>
	/// Gets a TVector3&lt;T&gt; corresponding to the (X, Y, X) components of this TVector3.
	/// </summary>
	public readonly TVector3<T> XYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(X, Y, X);
		}
	}

	/// <summary>
	/// Gets a TVector3&lt;T&gt; corresponding to the (X, Y, Y) components of this TVector3.
	/// </summary>
	public readonly TVector3<T> XYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(X, Y, Y);
		}
	}

	/// <summary>
	/// Gets or sets a TVector3&lt;T&gt; corresponding to the (X, Y, Z) components of this TVector3.
	/// </summary>
	public TVector3<T> XYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector3<T>(X, Y, Z);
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (X, Z, X) components of this TVector3.
	/// </summary>
	public readonly TVector3<T> XZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(X, Z, X);
		}
	}

	/// <summary>
	/// Gets or sets a TVector3&lt;T&gt; corresponding to the (X, Z, Y) components of this TVector3.
	/// </summary>
	public TVector3<T> XZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector3<T>(X, Z, Y);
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (X, Z, Z) components of this TVector3.
	/// </summary>
	public readonly TVector3<T> XZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(X, Z, Z);
		}
	}

	/// <summary>
	/// Gets a TVector3&lt;T&gt; corresponding to the (Y, X, X) components of this TVector3.
	/// </summary>
	public readonly TVector3<T> YXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(Y, X, X);
		}
	}

	/// <summary>
	/// Gets a TVector3&lt;T&gt; corresponding to the (Y, X, Y) components of this TVector3.
	/// </summary>
	public readonly TVector3<T> YXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(Y, X, Y);
		}
	}

	/// <summary>
	/// Gets or sets a TVector3&lt;T&gt; corresponding to the (Y, X, Z) components of this TVector3.
	/// </summary>
	public TVector3<T> YXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector3<T>(Y, X, Z);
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (Y, Y, X) components of this TVector3.
	/// </summary>
	public readonly TVector3<T> YYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(Y, Y, X);
		}
	}

	/// <summary>
	/// Gets a TVector3&lt;T&gt; corresponding to the (Y, Y, Y) components of this TVector3.
	/// </summary>
	public readonly TVector3<T> YYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(Y, Y, Y);
		}
	}

	/// <summary>
	/// Gets a TVector3&lt;T&gt; corresponding to the (Y, Y, Z) components of this TVector3.
	/// </summary>
	public readonly TVector3<T> YYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(Y, Y, Z);
		}
	}

	/// <summary>
	/// Gets or sets a TVector3&lt;T&gt; corresponding to the (Y, Z, X) components of this TVector3.
	/// </summary>
	public TVector3<T> YZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector3<T>(Y, Z, X);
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (Y, Z, Y) components of this TVector3.
	/// </summary>
	public readonly TVector3<T> YZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(Y, Z, Y);
		}
	}

	/// <summary>
	/// Gets a TVector3&lt;T&gt; corresponding to the (Y, Z, Z) components of this TVector3.
	/// </summary>
	public readonly TVector3<T> YZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(Y, Z, Z);
		}
	}

	/// <summary>
	/// Gets a TVector3&lt;T&gt; corresponding to the (Z, X, X) components of this TVector3.
	/// </summary>
	public readonly TVector3<T> ZXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(Z, X, X);
		}
	}

	/// <summary>
	/// Gets or sets a TVector3&lt;T&gt; corresponding to the (Z, X, Y) components of this TVector3.
	/// </summary>
	public TVector3<T> ZXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector3<T>(Z, X, Y);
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (Z, X, Z) components of this TVector3.
	/// </summary>
	public readonly TVector3<T> ZXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(Z, X, Z);
		}
	}

	/// <summary>
	/// Gets or sets a TVector3&lt;T&gt; corresponding to the (Z, Y, X) components of this TVector3.
	/// </summary>
	public TVector3<T> ZYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector3<T>(Z, Y, X);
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (Z, Y, Y) components of this TVector3.
	/// </summary>
	public readonly TVector3<T> ZYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(Z, Y, Y);
		}
	}

	/// <summary>
	/// Gets a TVector3&lt;T&gt; corresponding to the (Z, Y, Z) components of this TVector3.
	/// </summary>
	public readonly TVector3<T> ZYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(Z, Y, Z);
		}
	}

	/// <summary>
	/// Gets a TVector3&lt;T&gt; corresponding to the (Z, Z, X) components of this TVector3.
	/// </summary>
	public readonly TVector3<T> ZZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(Z, Z, X);
		}
	}

	/// <summary>
	/// Gets a TVector3&lt;T&gt; corresponding to the (Z, Z, Y) components of this TVector3.
	/// </summary>
	public readonly TVector3<T> ZZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(Z, Z, Y);
		}
	}

	/// <summary>
	/// Gets a TVector3&lt;T&gt; corresponding to the (Z, Z, Z) components of this TVector3.
	/// </summary>
	public readonly TVector3<T> ZZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(Z, Z, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, X, X, X) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> XXXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, X, X, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, X, X, Y) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> XXXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, X, X, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, X, X, Z) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> XXXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, X, X, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, X, Y, X) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> XXYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, X, Y, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, X, Y, Y) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> XXYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, X, Y, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, X, Y, Z) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> XXYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, X, Y, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, X, Z, X) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> XXZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, X, Z, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, X, Z, Y) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> XXZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, X, Z, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, X, Z, Z) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> XXZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, X, Z, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Y, X, X) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> XYXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, Y, X, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Y, X, Y) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> XYXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, Y, X, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Y, X, Z) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> XYXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, Y, X, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Y, Y, X) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> XYYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, Y, Y, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Y, Y, Y) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> XYYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, Y, Y, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Y, Y, Z) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> XYYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, Y, Y, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Y, Z, X) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> XYZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, Y, Z, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Y, Z, Y) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> XYZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, Y, Z, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Y, Z, Z) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> XYZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, Y, Z, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Z, X, X) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> XZXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, Z, X, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Z, X, Y) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> XZXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, Z, X, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Z, X, Z) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> XZXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, Z, X, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Z, Y, X) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> XZYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, Z, Y, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Z, Y, Y) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> XZYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, Z, Y, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Z, Y, Z) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> XZYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, Z, Y, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Z, Z, X) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> XZZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, Z, Z, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Z, Z, Y) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> XZZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, Z, Z, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Z, Z, Z) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> XZZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, Z, Z, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, X, X, X) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> YXXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, X, X, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, X, X, Y) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> YXXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, X, X, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, X, X, Z) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> YXXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, X, X, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, X, Y, X) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> YXYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, X, Y, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, X, Y, Y) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> YXYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, X, Y, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, X, Y, Z) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> YXYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, X, Y, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, X, Z, X) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> YXZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, X, Z, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, X, Z, Y) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> YXZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, X, Z, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, X, Z, Z) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> YXZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, X, Z, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Y, X, X) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> YYXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, Y, X, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Y, X, Y) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> YYXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, Y, X, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Y, X, Z) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> YYXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, Y, X, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Y, Y, X) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> YYYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, Y, Y, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Y, Y, Y) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> YYYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, Y, Y, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Y, Y, Z) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> YYYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, Y, Y, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Y, Z, X) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> YYZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, Y, Z, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Y, Z, Y) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> YYZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, Y, Z, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Y, Z, Z) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> YYZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, Y, Z, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Z, X, X) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> YZXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, Z, X, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Z, X, Y) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> YZXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, Z, X, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Z, X, Z) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> YZXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, Z, X, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Z, Y, X) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> YZYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, Z, Y, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Z, Y, Y) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> YZYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, Z, Y, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Z, Y, Z) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> YZYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, Z, Y, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Z, Z, X) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> YZZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, Z, Z, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Z, Z, Y) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> YZZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, Z, Z, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Z, Z, Z) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> YZZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, Z, Z, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, X, X, X) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> ZXXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, X, X, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, X, X, Y) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> ZXXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, X, X, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, X, X, Z) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> ZXXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, X, X, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, X, Y, X) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> ZXYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, X, Y, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, X, Y, Y) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> ZXYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, X, Y, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, X, Y, Z) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> ZXYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, X, Y, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, X, Z, X) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> ZXZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, X, Z, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, X, Z, Y) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> ZXZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, X, Z, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, X, Z, Z) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> ZXZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, X, Z, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Y, X, X) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> ZYXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, Y, X, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Y, X, Y) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> ZYXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, Y, X, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Y, X, Z) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> ZYXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, Y, X, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Y, Y, X) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> ZYYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, Y, Y, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Y, Y, Y) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> ZYYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, Y, Y, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Y, Y, Z) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> ZYYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, Y, Y, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Y, Z, X) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> ZYZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, Y, Z, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Y, Z, Y) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> ZYZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, Y, Z, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Y, Z, Z) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> ZYZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, Y, Z, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Z, X, X) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> ZZXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, Z, X, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Z, X, Y) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> ZZXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, Z, X, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Z, X, Z) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> ZZXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, Z, X, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Z, Y, X) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> ZZYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, Z, Y, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Z, Y, Y) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> ZZYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, Z, Y, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Z, Y, Z) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> ZZYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, Z, Y, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Z, Z, X) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> ZZZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, Z, Z, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Z, Z, Y) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> ZZZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, Z, Z, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Z, Z, Z) components of this TVector3.
	/// </summary>
	public readonly TVector4<T> ZZZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, Z, Z, Z);
		}
	}

	/// <summary>
	/// Creates a new TVector3 with all X, Y, and Z components initialized to the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public TVector3(T xyz)
		: this(xyz, xyz, xyz)
	{
	}

	/// <summary>
	/// Creates a new TVector3 from the specified TVector2 and z values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public TVector3(TVector2<T> xy, T z)
		: this(xy.X, xy.Y, z)
	{
	}

	/// <summary>
	/// Creates a new TVector3 from the specified x and TVector2 values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public TVector3(T x, TVector2<T> yz)
		: this(x, yz.X, yz.Y)
	{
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
			s.WriteToPath(node, "2", Z, WriteFlags.None, null, member);
		}
		else
		{
			s.ReflectiveWrite(node, this, null, member);
		}
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectTextSerializer, IOTNode>.ReadContentFrom(ObjectTextSerializer s, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (source is OTGroupNode g)
		{
			X = s.ReadFromPath<T>(g, "X", ReadFlags.None, null, member);
			Y = s.ReadFromPath<T>(g, "Y", ReadFlags.None, null, member);
			Z = s.ReadFromPath<T>(g, "Z", ReadFlags.None, null, member);
			return;
		}
		if (source is OTListNode l)
		{
			X = s.ReadFromPath<T>(l, "0", ReadFlags.None, null, member);
			Y = s.ReadFromPath<T>(l, "1", ReadFlags.None, null, member);
			Z = s.ReadFromPath<T>(l, "2", ReadFlags.None, null, member);
			return;
		}
		throw new DeserializeException("Unable to deserialize a TVector3 from ObjectText node at path " + source.PathAndPosWithFile + ".");
	}

	[CompilerGenerated]
	public readonly void Deconstruct(out T X, out T Y, out T Z)
	{
		X = this.X;
		Y = this.Y;
		Z = this.Z;
	}
}
