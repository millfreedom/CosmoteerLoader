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
/// Stores a vector of four values of generic type.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[GenerateSwizzles(new string[] { "X", "Y", "Z", "W" }, "TVector2<T>", new string[] { "X", "Y" })]
[GenerateSwizzles(new string[] { "X", "Y", "Z", "W" }, "TVector3<T>", new string[] { "X", "Y", "Z" })]
[GenerateSwizzles(new string[] { "X", "Y", "Z", "W" }, "TVector4<T>", new string[] { "X", "Y", "Z", "W" })]
public record struct TVector4<T>(T X, T Y, T Z, T W) : IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>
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

	[Serialize(InheritMember = true)]
	[PortableHash]
	public T W;

	/// <summary>
	/// Gets a TVector2&lt;T&gt; corresponding to the (X, X) components of this TVector4.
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
	/// Gets or sets a TVector2&lt;T&gt; corresponding to the (X, Y) components of this TVector4.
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
	/// Gets or sets a TVector2&lt;T&gt; corresponding to the (X, Z) components of this TVector4.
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
	/// Gets or sets a TVector2&lt;T&gt; corresponding to the (X, W) components of this TVector4.
	/// </summary>
	public TVector2<T> XW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector2<T>(X, W);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			X = value.X;
			W = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a TVector2&lt;T&gt; corresponding to the (Y, X) components of this TVector4.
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
	/// Gets a TVector2&lt;T&gt; corresponding to the (Y, Y) components of this TVector4.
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
	/// Gets or sets a TVector2&lt;T&gt; corresponding to the (Y, Z) components of this TVector4.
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
	/// Gets or sets a TVector2&lt;T&gt; corresponding to the (Y, W) components of this TVector4.
	/// </summary>
	public TVector2<T> YW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector2<T>(Y, W);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Y = value.X;
			W = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a TVector2&lt;T&gt; corresponding to the (Z, X) components of this TVector4.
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
	/// Gets or sets a TVector2&lt;T&gt; corresponding to the (Z, Y) components of this TVector4.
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
	/// Gets a TVector2&lt;T&gt; corresponding to the (Z, Z) components of this TVector4.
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
	/// Gets or sets a TVector2&lt;T&gt; corresponding to the (Z, W) components of this TVector4.
	/// </summary>
	public TVector2<T> ZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector2<T>(Z, W);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			Z = value.X;
			W = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a TVector2&lt;T&gt; corresponding to the (W, X) components of this TVector4.
	/// </summary>
	public TVector2<T> WX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector2<T>(W, X);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			W = value.X;
			X = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a TVector2&lt;T&gt; corresponding to the (W, Y) components of this TVector4.
	/// </summary>
	public TVector2<T> WY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector2<T>(W, Y);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			W = value.X;
			Y = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a TVector2&lt;T&gt; corresponding to the (W, Z) components of this TVector4.
	/// </summary>
	public TVector2<T> WZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector2<T>(W, Z);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			W = value.X;
			Z = value.Y;
		}
	}

	/// <summary>
	/// Gets a TVector2&lt;T&gt; corresponding to the (W, W) components of this TVector4.
	/// </summary>
	public readonly TVector2<T> WW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector2<T>(W, W);
		}
	}

	/// <summary>
	/// Gets a TVector3&lt;T&gt; corresponding to the (X, X, X) components of this TVector4.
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (X, X, Y) components of this TVector4.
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (X, X, Z) components of this TVector4.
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (X, X, W) components of this TVector4.
	/// </summary>
	public readonly TVector3<T> XXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(X, X, W);
		}
	}

	/// <summary>
	/// Gets a TVector3&lt;T&gt; corresponding to the (X, Y, X) components of this TVector4.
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (X, Y, Y) components of this TVector4.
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
	/// Gets or sets a TVector3&lt;T&gt; corresponding to the (X, Y, Z) components of this TVector4.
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
	/// Gets or sets a TVector3&lt;T&gt; corresponding to the (X, Y, W) components of this TVector4.
	/// </summary>
	public TVector3<T> XYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector3<T>(X, Y, W);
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (X, Z, X) components of this TVector4.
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
	/// Gets or sets a TVector3&lt;T&gt; corresponding to the (X, Z, Y) components of this TVector4.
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (X, Z, Z) components of this TVector4.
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
	/// Gets or sets a TVector3&lt;T&gt; corresponding to the (X, Z, W) components of this TVector4.
	/// </summary>
	public TVector3<T> XZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector3<T>(X, Z, W);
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (X, W, X) components of this TVector4.
	/// </summary>
	public readonly TVector3<T> XWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(X, W, X);
		}
	}

	/// <summary>
	/// Gets or sets a TVector3&lt;T&gt; corresponding to the (X, W, Y) components of this TVector4.
	/// </summary>
	public TVector3<T> XWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector3<T>(X, W, Y);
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
	/// Gets or sets a TVector3&lt;T&gt; corresponding to the (X, W, Z) components of this TVector4.
	/// </summary>
	public TVector3<T> XWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector3<T>(X, W, Z);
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (X, W, W) components of this TVector4.
	/// </summary>
	public readonly TVector3<T> XWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(X, W, W);
		}
	}

	/// <summary>
	/// Gets a TVector3&lt;T&gt; corresponding to the (Y, X, X) components of this TVector4.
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (Y, X, Y) components of this TVector4.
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
	/// Gets or sets a TVector3&lt;T&gt; corresponding to the (Y, X, Z) components of this TVector4.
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
	/// Gets or sets a TVector3&lt;T&gt; corresponding to the (Y, X, W) components of this TVector4.
	/// </summary>
	public TVector3<T> YXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector3<T>(Y, X, W);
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (Y, Y, X) components of this TVector4.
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (Y, Y, Y) components of this TVector4.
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (Y, Y, Z) components of this TVector4.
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (Y, Y, W) components of this TVector4.
	/// </summary>
	public readonly TVector3<T> YYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(Y, Y, W);
		}
	}

	/// <summary>
	/// Gets or sets a TVector3&lt;T&gt; corresponding to the (Y, Z, X) components of this TVector4.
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (Y, Z, Y) components of this TVector4.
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (Y, Z, Z) components of this TVector4.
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
	/// Gets or sets a TVector3&lt;T&gt; corresponding to the (Y, Z, W) components of this TVector4.
	/// </summary>
	public TVector3<T> YZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector3<T>(Y, Z, W);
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
	/// Gets or sets a TVector3&lt;T&gt; corresponding to the (Y, W, X) components of this TVector4.
	/// </summary>
	public TVector3<T> YWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector3<T>(Y, W, X);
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (Y, W, Y) components of this TVector4.
	/// </summary>
	public readonly TVector3<T> YWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(Y, W, Y);
		}
	}

	/// <summary>
	/// Gets or sets a TVector3&lt;T&gt; corresponding to the (Y, W, Z) components of this TVector4.
	/// </summary>
	public TVector3<T> YWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector3<T>(Y, W, Z);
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (Y, W, W) components of this TVector4.
	/// </summary>
	public readonly TVector3<T> YWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(Y, W, W);
		}
	}

	/// <summary>
	/// Gets a TVector3&lt;T&gt; corresponding to the (Z, X, X) components of this TVector4.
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
	/// Gets or sets a TVector3&lt;T&gt; corresponding to the (Z, X, Y) components of this TVector4.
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (Z, X, Z) components of this TVector4.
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
	/// Gets or sets a TVector3&lt;T&gt; corresponding to the (Z, X, W) components of this TVector4.
	/// </summary>
	public TVector3<T> ZXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector3<T>(Z, X, W);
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
	/// Gets or sets a TVector3&lt;T&gt; corresponding to the (Z, Y, X) components of this TVector4.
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (Z, Y, Y) components of this TVector4.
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (Z, Y, Z) components of this TVector4.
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
	/// Gets or sets a TVector3&lt;T&gt; corresponding to the (Z, Y, W) components of this TVector4.
	/// </summary>
	public TVector3<T> ZYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector3<T>(Z, Y, W);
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (Z, Z, X) components of this TVector4.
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (Z, Z, Y) components of this TVector4.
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (Z, Z, Z) components of this TVector4.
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (Z, Z, W) components of this TVector4.
	/// </summary>
	public readonly TVector3<T> ZZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(Z, Z, W);
		}
	}

	/// <summary>
	/// Gets or sets a TVector3&lt;T&gt; corresponding to the (Z, W, X) components of this TVector4.
	/// </summary>
	public TVector3<T> ZWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector3<T>(Z, W, X);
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
	/// Gets or sets a TVector3&lt;T&gt; corresponding to the (Z, W, Y) components of this TVector4.
	/// </summary>
	public TVector3<T> ZWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector3<T>(Z, W, Y);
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (Z, W, Z) components of this TVector4.
	/// </summary>
	public readonly TVector3<T> ZWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(Z, W, Z);
		}
	}

	/// <summary>
	/// Gets a TVector3&lt;T&gt; corresponding to the (Z, W, W) components of this TVector4.
	/// </summary>
	public readonly TVector3<T> ZWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(Z, W, W);
		}
	}

	/// <summary>
	/// Gets a TVector3&lt;T&gt; corresponding to the (W, X, X) components of this TVector4.
	/// </summary>
	public readonly TVector3<T> WXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(W, X, X);
		}
	}

	/// <summary>
	/// Gets or sets a TVector3&lt;T&gt; corresponding to the (W, X, Y) components of this TVector4.
	/// </summary>
	public TVector3<T> WXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector3<T>(W, X, Y);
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
	/// Gets or sets a TVector3&lt;T&gt; corresponding to the (W, X, Z) components of this TVector4.
	/// </summary>
	public TVector3<T> WXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector3<T>(W, X, Z);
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (W, X, W) components of this TVector4.
	/// </summary>
	public readonly TVector3<T> WXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(W, X, W);
		}
	}

	/// <summary>
	/// Gets or sets a TVector3&lt;T&gt; corresponding to the (W, Y, X) components of this TVector4.
	/// </summary>
	public TVector3<T> WYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector3<T>(W, Y, X);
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (W, Y, Y) components of this TVector4.
	/// </summary>
	public readonly TVector3<T> WYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(W, Y, Y);
		}
	}

	/// <summary>
	/// Gets or sets a TVector3&lt;T&gt; corresponding to the (W, Y, Z) components of this TVector4.
	/// </summary>
	public TVector3<T> WYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector3<T>(W, Y, Z);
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (W, Y, W) components of this TVector4.
	/// </summary>
	public readonly TVector3<T> WYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(W, Y, W);
		}
	}

	/// <summary>
	/// Gets or sets a TVector3&lt;T&gt; corresponding to the (W, Z, X) components of this TVector4.
	/// </summary>
	public TVector3<T> WZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector3<T>(W, Z, X);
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
	/// Gets or sets a TVector3&lt;T&gt; corresponding to the (W, Z, Y) components of this TVector4.
	/// </summary>
	public TVector3<T> WZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector3<T>(W, Z, Y);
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (W, Z, Z) components of this TVector4.
	/// </summary>
	public readonly TVector3<T> WZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(W, Z, Z);
		}
	}

	/// <summary>
	/// Gets a TVector3&lt;T&gt; corresponding to the (W, Z, W) components of this TVector4.
	/// </summary>
	public readonly TVector3<T> WZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(W, Z, W);
		}
	}

	/// <summary>
	/// Gets a TVector3&lt;T&gt; corresponding to the (W, W, X) components of this TVector4.
	/// </summary>
	public readonly TVector3<T> WWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(W, W, X);
		}
	}

	/// <summary>
	/// Gets a TVector3&lt;T&gt; corresponding to the (W, W, Y) components of this TVector4.
	/// </summary>
	public readonly TVector3<T> WWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(W, W, Y);
		}
	}

	/// <summary>
	/// Gets a TVector3&lt;T&gt; corresponding to the (W, W, Z) components of this TVector4.
	/// </summary>
	public readonly TVector3<T> WWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(W, W, Z);
		}
	}

	/// <summary>
	/// Gets a TVector3&lt;T&gt; corresponding to the (W, W, W) components of this TVector4.
	/// </summary>
	public readonly TVector3<T> WWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector3<T>(W, W, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, X, X, X) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, X, X, Y) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, X, X, Z) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, X, X, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XXXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, X, X, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, X, Y, X) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, X, Y, Y) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, X, Y, Z) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, X, Y, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XXYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, X, Y, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, X, Z, X) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, X, Z, Y) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, X, Z, Z) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, X, Z, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XXZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, X, Z, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, X, W, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XXWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, X, W, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, X, W, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XXWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, X, W, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, X, W, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XXWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, X, W, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, X, W, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XXWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, X, W, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Y, X, X) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Y, X, Y) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Y, X, Z) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Y, X, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XYXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, Y, X, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Y, Y, X) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Y, Y, Y) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Y, Y, Z) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Y, Y, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XYYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, Y, Y, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Y, Z, X) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Y, Z, Y) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Y, Z, Z) components of this TVector4.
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
	/// Gets or sets a TVector4&lt;T&gt; corresponding to the (X, Y, Z, W) components of this TVector4.
	/// </summary>
	public TVector4<T> XYZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector4<T>(X, Y, Z, W);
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Y, W, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XYWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, Y, W, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Y, W, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XYWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, Y, W, Y);
		}
	}

	/// <summary>
	/// Gets or sets a TVector4&lt;T&gt; corresponding to the (X, Y, W, Z) components of this TVector4.
	/// </summary>
	public TVector4<T> XYWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector4<T>(X, Y, W, Z);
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Y, W, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XYWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, Y, W, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Z, X, X) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Z, X, Y) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Z, X, Z) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Z, X, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XZXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, Z, X, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Z, Y, X) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Z, Y, Y) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Z, Y, Z) components of this TVector4.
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
	/// Gets or sets a TVector4&lt;T&gt; corresponding to the (X, Z, Y, W) components of this TVector4.
	/// </summary>
	public TVector4<T> XZYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector4<T>(X, Z, Y, W);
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Z, Z, X) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Z, Z, Y) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Z, Z, Z) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Z, Z, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XZZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, Z, Z, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Z, W, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XZWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, Z, W, X);
		}
	}

	/// <summary>
	/// Gets or sets a TVector4&lt;T&gt; corresponding to the (X, Z, W, Y) components of this TVector4.
	/// </summary>
	public TVector4<T> XZWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector4<T>(X, Z, W, Y);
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Z, W, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XZWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, Z, W, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Z, W, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XZWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, Z, W, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, W, X, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XWXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, W, X, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, W, X, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XWXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, W, X, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, W, X, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XWXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, W, X, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, W, X, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XWXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, W, X, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, W, Y, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XWYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, W, Y, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, W, Y, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XWYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, W, Y, Y);
		}
	}

	/// <summary>
	/// Gets or sets a TVector4&lt;T&gt; corresponding to the (X, W, Y, Z) components of this TVector4.
	/// </summary>
	public TVector4<T> XWYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector4<T>(X, W, Y, Z);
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, W, Y, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XWYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, W, Y, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, W, Z, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XWZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, W, Z, X);
		}
	}

	/// <summary>
	/// Gets or sets a TVector4&lt;T&gt; corresponding to the (X, W, Z, Y) components of this TVector4.
	/// </summary>
	public TVector4<T> XWZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector4<T>(X, W, Z, Y);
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, W, Z, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XWZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, W, Z, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, W, Z, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XWZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, W, Z, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, W, W, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XWWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, W, W, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, W, W, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XWWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, W, W, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, W, W, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XWWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, W, W, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, W, W, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> XWWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(X, W, W, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, X, X, X) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, X, X, Y) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, X, X, Z) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, X, X, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YXXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, X, X, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, X, Y, X) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, X, Y, Y) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, X, Y, Z) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, X, Y, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YXYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, X, Y, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, X, Z, X) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, X, Z, Y) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, X, Z, Z) components of this TVector4.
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
	/// Gets or sets a TVector4&lt;T&gt; corresponding to the (Y, X, Z, W) components of this TVector4.
	/// </summary>
	public TVector4<T> YXZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector4<T>(Y, X, Z, W);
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, X, W, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YXWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, X, W, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, X, W, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YXWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, X, W, Y);
		}
	}

	/// <summary>
	/// Gets or sets a TVector4&lt;T&gt; corresponding to the (Y, X, W, Z) components of this TVector4.
	/// </summary>
	public TVector4<T> YXWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector4<T>(Y, X, W, Z);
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, X, W, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YXWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, X, W, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Y, X, X) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Y, X, Y) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Y, X, Z) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Y, X, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YYXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, Y, X, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Y, Y, X) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Y, Y, Y) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Y, Y, Z) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Y, Y, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YYYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, Y, Y, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Y, Z, X) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Y, Z, Y) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Y, Z, Z) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Y, Z, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YYZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, Y, Z, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Y, W, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YYWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, Y, W, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Y, W, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YYWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, Y, W, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Y, W, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YYWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, Y, W, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Y, W, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YYWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, Y, W, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Z, X, X) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Z, X, Y) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Z, X, Z) components of this TVector4.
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
	/// Gets or sets a TVector4&lt;T&gt; corresponding to the (Y, Z, X, W) components of this TVector4.
	/// </summary>
	public TVector4<T> YZXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector4<T>(Y, Z, X, W);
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Z, Y, X) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Z, Y, Y) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Z, Y, Z) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Z, Y, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YZYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, Z, Y, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Z, Z, X) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Z, Z, Y) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Z, Z, Z) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Z, Z, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YZZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, Z, Z, W);
		}
	}

	/// <summary>
	/// Gets or sets a TVector4&lt;T&gt; corresponding to the (Y, Z, W, X) components of this TVector4.
	/// </summary>
	public TVector4<T> YZWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector4<T>(Y, Z, W, X);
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Z, W, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YZWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, Z, W, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Z, W, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YZWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, Z, W, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Z, W, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YZWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, Z, W, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, W, X, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YWXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, W, X, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, W, X, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YWXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, W, X, Y);
		}
	}

	/// <summary>
	/// Gets or sets a TVector4&lt;T&gt; corresponding to the (Y, W, X, Z) components of this TVector4.
	/// </summary>
	public TVector4<T> YWXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector4<T>(Y, W, X, Z);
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, W, X, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YWXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, W, X, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, W, Y, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YWYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, W, Y, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, W, Y, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YWYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, W, Y, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, W, Y, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YWYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, W, Y, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, W, Y, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YWYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, W, Y, W);
		}
	}

	/// <summary>
	/// Gets or sets a TVector4&lt;T&gt; corresponding to the (Y, W, Z, X) components of this TVector4.
	/// </summary>
	public TVector4<T> YWZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector4<T>(Y, W, Z, X);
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, W, Z, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YWZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, W, Z, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, W, Z, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YWZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, W, Z, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, W, Z, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YWZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, W, Z, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, W, W, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YWWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, W, W, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, W, W, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YWWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, W, W, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, W, W, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YWWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, W, W, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, W, W, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> YWWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Y, W, W, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, X, X, X) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, X, X, Y) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, X, X, Z) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, X, X, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZXXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, X, X, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, X, Y, X) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, X, Y, Y) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, X, Y, Z) components of this TVector4.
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
	/// Gets or sets a TVector4&lt;T&gt; corresponding to the (Z, X, Y, W) components of this TVector4.
	/// </summary>
	public TVector4<T> ZXYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector4<T>(Z, X, Y, W);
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, X, Z, X) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, X, Z, Y) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, X, Z, Z) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, X, Z, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZXZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, X, Z, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, X, W, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZXWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, X, W, X);
		}
	}

	/// <summary>
	/// Gets or sets a TVector4&lt;T&gt; corresponding to the (Z, X, W, Y) components of this TVector4.
	/// </summary>
	public TVector4<T> ZXWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector4<T>(Z, X, W, Y);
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, X, W, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZXWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, X, W, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, X, W, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZXWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, X, W, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Y, X, X) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Y, X, Y) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Y, X, Z) components of this TVector4.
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
	/// Gets or sets a TVector4&lt;T&gt; corresponding to the (Z, Y, X, W) components of this TVector4.
	/// </summary>
	public TVector4<T> ZYXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector4<T>(Z, Y, X, W);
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Y, Y, X) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Y, Y, Y) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Y, Y, Z) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Y, Y, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZYYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, Y, Y, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Y, Z, X) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Y, Z, Y) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Y, Z, Z) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Y, Z, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZYZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, Y, Z, W);
		}
	}

	/// <summary>
	/// Gets or sets a TVector4&lt;T&gt; corresponding to the (Z, Y, W, X) components of this TVector4.
	/// </summary>
	public TVector4<T> ZYWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector4<T>(Z, Y, W, X);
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Y, W, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZYWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, Y, W, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Y, W, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZYWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, Y, W, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Y, W, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZYWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, Y, W, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Z, X, X) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Z, X, Y) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Z, X, Z) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Z, X, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZZXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, Z, X, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Z, Y, X) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Z, Y, Y) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Z, Y, Z) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Z, Y, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZZYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, Z, Y, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Z, Z, X) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Z, Z, Y) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Z, Z, Z) components of this TVector4.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Z, Z, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZZZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, Z, Z, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Z, W, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZZWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, Z, W, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Z, W, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZZWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, Z, W, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Z, W, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZZWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, Z, W, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, Z, W, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZZWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, Z, W, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, W, X, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZWXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, W, X, X);
		}
	}

	/// <summary>
	/// Gets or sets a TVector4&lt;T&gt; corresponding to the (Z, W, X, Y) components of this TVector4.
	/// </summary>
	public TVector4<T> ZWXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector4<T>(Z, W, X, Y);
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, W, X, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZWXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, W, X, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, W, X, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZWXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, W, X, W);
		}
	}

	/// <summary>
	/// Gets or sets a TVector4&lt;T&gt; corresponding to the (Z, W, Y, X) components of this TVector4.
	/// </summary>
	public TVector4<T> ZWYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector4<T>(Z, W, Y, X);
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, W, Y, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZWYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, W, Y, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, W, Y, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZWYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, W, Y, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, W, Y, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZWYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, W, Y, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, W, Z, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZWZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, W, Z, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, W, Z, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZWZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, W, Z, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, W, Z, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZWZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, W, Z, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, W, Z, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZWZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, W, Z, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, W, W, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZWWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, W, W, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, W, W, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZWWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, W, W, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, W, W, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZWWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, W, W, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (Z, W, W, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> ZWWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(Z, W, W, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, X, X, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WXXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, X, X, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, X, X, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WXXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, X, X, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, X, X, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WXXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, X, X, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, X, X, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WXXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, X, X, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, X, Y, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WXYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, X, Y, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, X, Y, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WXYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, X, Y, Y);
		}
	}

	/// <summary>
	/// Gets or sets a TVector4&lt;T&gt; corresponding to the (W, X, Y, Z) components of this TVector4.
	/// </summary>
	public TVector4<T> WXYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector4<T>(W, X, Y, Z);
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, X, Y, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WXYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, X, Y, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, X, Z, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WXZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, X, Z, X);
		}
	}

	/// <summary>
	/// Gets or sets a TVector4&lt;T&gt; corresponding to the (W, X, Z, Y) components of this TVector4.
	/// </summary>
	public TVector4<T> WXZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector4<T>(W, X, Z, Y);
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, X, Z, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WXZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, X, Z, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, X, Z, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WXZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, X, Z, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, X, W, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WXWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, X, W, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, X, W, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WXWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, X, W, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, X, W, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WXWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, X, W, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, X, W, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WXWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, X, W, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, Y, X, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WYXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, Y, X, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, Y, X, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WYXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, Y, X, Y);
		}
	}

	/// <summary>
	/// Gets or sets a TVector4&lt;T&gt; corresponding to the (W, Y, X, Z) components of this TVector4.
	/// </summary>
	public TVector4<T> WYXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector4<T>(W, Y, X, Z);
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, Y, X, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WYXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, Y, X, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, Y, Y, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WYYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, Y, Y, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, Y, Y, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WYYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, Y, Y, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, Y, Y, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WYYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, Y, Y, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, Y, Y, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WYYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, Y, Y, W);
		}
	}

	/// <summary>
	/// Gets or sets a TVector4&lt;T&gt; corresponding to the (W, Y, Z, X) components of this TVector4.
	/// </summary>
	public TVector4<T> WYZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector4<T>(W, Y, Z, X);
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, Y, Z, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WYZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, Y, Z, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, Y, Z, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WYZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, Y, Z, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, Y, Z, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WYZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, Y, Z, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, Y, W, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WYWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, Y, W, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, Y, W, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WYWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, Y, W, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, Y, W, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WYWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, Y, W, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, Y, W, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WYWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, Y, W, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, Z, X, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WZXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, Z, X, X);
		}
	}

	/// <summary>
	/// Gets or sets a TVector4&lt;T&gt; corresponding to the (W, Z, X, Y) components of this TVector4.
	/// </summary>
	public TVector4<T> WZXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector4<T>(W, Z, X, Y);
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, Z, X, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WZXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, Z, X, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, Z, X, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WZXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, Z, X, W);
		}
	}

	/// <summary>
	/// Gets or sets a TVector4&lt;T&gt; corresponding to the (W, Z, Y, X) components of this TVector4.
	/// </summary>
	public TVector4<T> WZYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new TVector4<T>(W, Z, Y, X);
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, Z, Y, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WZYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, Z, Y, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, Z, Y, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WZYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, Z, Y, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, Z, Y, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WZYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, Z, Y, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, Z, Z, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WZZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, Z, Z, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, Z, Z, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WZZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, Z, Z, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, Z, Z, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WZZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, Z, Z, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, Z, Z, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WZZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, Z, Z, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, Z, W, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WZWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, Z, W, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, Z, W, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WZWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, Z, W, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, Z, W, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WZWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, Z, W, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, Z, W, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WZWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, Z, W, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, W, X, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WWXX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, W, X, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, W, X, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WWXY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, W, X, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, W, X, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WWXZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, W, X, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, W, X, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WWXW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, W, X, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, W, Y, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WWYX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, W, Y, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, W, Y, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WWYY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, W, Y, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, W, Y, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WWYZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, W, Y, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, W, Y, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WWYW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, W, Y, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, W, Z, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WWZX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, W, Z, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, W, Z, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WWZY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, W, Z, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, W, Z, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WWZZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, W, Z, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, W, Z, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WWZW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, W, Z, W);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, W, W, X) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WWWX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, W, W, X);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, W, W, Y) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WWWY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, W, W, Y);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, W, W, Z) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WWWZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, W, W, Z);
		}
	}

	/// <summary>
	/// Gets a TVector4&lt;T&gt; corresponding to the (W, W, W, W) components of this TVector4.
	/// </summary>
	public readonly TVector4<T> WWWW
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new TVector4<T>(W, W, W, W);
		}
	}

	/// <summary>
	/// Creates a new TVector3 with all X, Y, Z, and W components initialized to the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public TVector4(T xyzw)
		: this(xyzw, xyzw, xyzw, xyzw)
	{
	}

	/// <summary>
	/// Creates a new TVector4 from the specified TVector2, z, and w values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public TVector4(in TVector2<T> xy, T z, T w)
		: this(xy.X, xy.Y, z, w)
	{
	}

	/// <summary>
	/// Creates a new TVector4 from the specified x, TVector2, w values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public TVector4(T x, in TVector2<T> yz, T w)
		: this(x, yz.X, yz.Y, w)
	{
	}

	/// <summary>
	/// Creates a new TVector4 from the specified x, y, and TVector2 values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public TVector4(T x, T y, in TVector2<T> zw)
		: this(x, y, zw.X, zw.Y)
	{
	}

	/// <summary>
	/// Creates a new TVector4 from the specified TVector3 and w values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public TVector4(in TVector3<T> xyz, T w)
		: this(xyz.X, xyz.Y, xyz.Z, w)
	{
	}

	/// <summary>
	/// Creates a new TVector4 from the specified TVector3 and w values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public TVector4(T x, in TVector3<T> yzw)
		: this(x, yzw.X, yzw.Y, yzw.Z)
	{
	}

	/// <summary>
	/// Creates a new TVector4 from the specified TVector2 values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public TVector4(in TVector2<T> xy, in TVector2<T> zw)
		: this(xy.X, xy.Y, zw.X, zw.Y)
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
			s.WriteToPath(node, "3", W, WriteFlags.None, null, member);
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
			W = s.ReadFromPath<T>(g, "W", ReadFlags.None, null, member);
			return;
		}
		if (source is OTListNode l)
		{
			X = s.ReadFromPath<T>(l, "0", ReadFlags.None, null, member);
			Y = s.ReadFromPath<T>(l, "1", ReadFlags.None, null, member);
			Z = s.ReadFromPath<T>(l, "2", ReadFlags.None, null, member);
			W = s.ReadFromPath<T>(l, "3", ReadFlags.None, null, member);
			return;
		}
		throw new DeserializeException("Unable to deserialize a TVector4 from ObjectText node at path " + source.PathAndPosWithFile + ".");
	}

	[CompilerGenerated]
	public readonly void Deconstruct(out T X, out T Y, out T Z, out T W)
	{
		X = this.X;
		Y = this.Y;
		Z = this.Z;
		W = this.W;
	}
}
