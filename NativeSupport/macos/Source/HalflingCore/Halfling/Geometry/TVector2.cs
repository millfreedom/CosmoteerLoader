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
/// Stores a vector of two values of generic type.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[GenerateSwizzles(new string[] { "X", "Y" }, "TVector2<T>", new string[] { "X", "Y" })]
[GenerateSwizzles(new string[] { "X", "Y" }, "TVector3<T>", new string[] { "X", "Y", "Z" })]
[GenerateSwizzles(new string[] { "X", "Y" }, "TVector4<T>", new string[] { "X", "Y", "Z", "W" })]
public record struct TVector2<T>(T X, T Y) : IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>
{
	[Serialize(InheritMember = true)]
	[PortableHash]
	public T X;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public T Y;

	/// <summary>
	/// Gets a TVector2&lt;T&gt; corresponding to the (X, X) components of this TVector2.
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
	/// Gets or sets a TVector2&lt;T&gt; corresponding to the (X, Y) components of this TVector2.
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
	/// Gets or sets a TVector2&lt;T&gt; corresponding to the (Y, X) components of this TVector2.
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
	/// Gets a TVector2&lt;T&gt; corresponding to the (Y, Y) components of this TVector2.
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (X, X, X) components of this TVector2.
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (X, X, Y) components of this TVector2.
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (X, Y, X) components of this TVector2.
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (X, Y, Y) components of this TVector2.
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (Y, X, X) components of this TVector2.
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (Y, X, Y) components of this TVector2.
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (Y, Y, X) components of this TVector2.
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
	/// Gets a TVector3&lt;T&gt; corresponding to the (Y, Y, Y) components of this TVector2.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, X, X, X) components of this TVector2.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, X, X, Y) components of this TVector2.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, X, Y, X) components of this TVector2.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, X, Y, Y) components of this TVector2.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Y, X, X) components of this TVector2.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Y, X, Y) components of this TVector2.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Y, Y, X) components of this TVector2.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (X, Y, Y, Y) components of this TVector2.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, X, X, X) components of this TVector2.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, X, X, Y) components of this TVector2.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, X, Y, X) components of this TVector2.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, X, Y, Y) components of this TVector2.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Y, X, X) components of this TVector2.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Y, X, Y) components of this TVector2.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Y, Y, X) components of this TVector2.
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
	/// Gets a TVector4&lt;T&gt; corresponding to the (Y, Y, Y, Y) components of this TVector2.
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
	/// Creates a new TVector2 with both X and Y components initialized to the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public TVector2(T xy)
		: this(xy, xy)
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
			return;
		}
		if (source is OTListNode l)
		{
			X = s.ReadFromPath<T>(l, "0", ReadFlags.None, null, member);
			Y = s.ReadFromPath<T>(l, "1", ReadFlags.None, null, member);
			return;
		}
		throw new DeserializeException("Unable to deserialize a TVector2 from ObjectText node at path " + source.PathAndPosWithFile + ".");
	}

	[CompilerGenerated]
	public readonly void Deconstruct(out T X, out T Y)
	{
		X = this.X;
		Y = this.Y;
	}
}
