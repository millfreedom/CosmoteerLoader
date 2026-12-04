using System;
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
/// Stores a 2-dimensional point or displacement in space as two integer values.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[GenerateSwizzles(new string[] { "X", "Y" }, "IntVector2", new string[] { "X", "Y" })]
[GenerateSwizzles(new string[] { "X", "Y" }, "IntVector3", new string[] { "X", "Y", "Z" })]
[GenerateSwizzles(new string[] { "X", "Y" }, "IntVector4", new string[] { "X", "Y", "Z", "W" })]
public struct IntVector2 : IEquatable<IntVector2>, IComparable, IComparable<IntVector2>, IEditable, IFormattable, IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IBinarySerializable, IBaseSerializable<BinarySerializer, BinaryWriter>, IObjectBitsSerializable, IBaseSerializable<ObjectBitsSerializer, OBNode>, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>, IBinaryContentDeserializable, IBaseContentDeserializable<BinarySerializer, BinaryReader>, IObjectBitsContentDeserializable, IBaseContentDeserializable<ObjectBitsSerializer, OBNode>, IEqualityOperators<IntVector2, IntVector2, bool>, IAdditionOperators<IntVector2, IntVector2, IntVector2>, ISubtractionOperators<IntVector2, IntVector2, IntVector2>, IUnaryNegationOperators<IntVector2, IntVector2>, IMultiplyOperators<IntVector2, IntVector2, IntVector2>, IDivisionOperators<IntVector2, IntVector2, IntVector2>, IModulusOperators<IntVector2, IntVector2, IntVector2>, IMultiplyOperators<IntVector2, int, IntVector2>, IDivisionOperators<IntVector2, int, IntVector2>, IModulusOperators<IntVector2, int, IntVector2>, IAdditiveIdentity<IntVector2, IntVector2>, IMultiplicativeIdentity<IntVector2, IntVector2>
{
	public static readonly IntVector2 Zero;

	public static readonly IntVector2 One = new IntVector2(1, 1);

	[Serialize(InheritMember = true)]
	[PortableHash]
	public int X;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public int Y;

	static IntVector2 IAdditiveIdentity<IntVector2, IntVector2>.AdditiveIdentity => Zero;

	static IntVector2 IMultiplicativeIdentity<IntVector2, IntVector2>.MultiplicativeIdentity => One;

	/// <summary>
	/// Gets the origin-relative quadrant in which this IntVector2 exists.
	/// </summary>
	public readonly Quadrant Quadrant
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			if (X < 0)
			{
				if (Y < 0)
				{
					return Quadrant.TopLeft;
				}
				return Quadrant.BottomLeft;
			}
			if (Y < 0)
			{
				return Quadrant.TopRight;
			}
			return Quadrant.BottomRight;
		}
	}

	/// <summary>
	/// Gets a IntVector2 corresponding to the (X, X) components of this IntVector2.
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
	/// Gets or sets a IntVector2 corresponding to the (X, Y) components of this IntVector2.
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
	/// Gets or sets a IntVector2 corresponding to the (Y, X) components of this IntVector2.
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
	/// Gets a IntVector2 corresponding to the (Y, Y) components of this IntVector2.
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
	/// Gets a IntVector3 corresponding to the (X, X, X) components of this IntVector2.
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
	/// Gets a IntVector3 corresponding to the (X, X, Y) components of this IntVector2.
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
	/// Gets a IntVector3 corresponding to the (X, Y, X) components of this IntVector2.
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
	/// Gets a IntVector3 corresponding to the (X, Y, Y) components of this IntVector2.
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
	/// Gets a IntVector3 corresponding to the (Y, X, X) components of this IntVector2.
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
	/// Gets a IntVector3 corresponding to the (Y, X, Y) components of this IntVector2.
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
	/// Gets a IntVector3 corresponding to the (Y, Y, X) components of this IntVector2.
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
	/// Gets a IntVector3 corresponding to the (Y, Y, Y) components of this IntVector2.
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
	/// Gets a IntVector4 corresponding to the (X, X, X, X) components of this IntVector2.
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
	/// Gets a IntVector4 corresponding to the (X, X, X, Y) components of this IntVector2.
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
	/// Gets a IntVector4 corresponding to the (X, X, Y, X) components of this IntVector2.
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
	/// Gets a IntVector4 corresponding to the (X, X, Y, Y) components of this IntVector2.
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
	/// Gets a IntVector4 corresponding to the (X, Y, X, X) components of this IntVector2.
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
	/// Gets a IntVector4 corresponding to the (X, Y, X, Y) components of this IntVector2.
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
	/// Gets a IntVector4 corresponding to the (X, Y, Y, X) components of this IntVector2.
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
	/// Gets a IntVector4 corresponding to the (X, Y, Y, Y) components of this IntVector2.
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
	/// Gets a IntVector4 corresponding to the (Y, X, X, X) components of this IntVector2.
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
	/// Gets a IntVector4 corresponding to the (Y, X, X, Y) components of this IntVector2.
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
	/// Gets a IntVector4 corresponding to the (Y, X, Y, X) components of this IntVector2.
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
	/// Gets a IntVector4 corresponding to the (Y, X, Y, Y) components of this IntVector2.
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
	/// Gets a IntVector4 corresponding to the (Y, Y, X, X) components of this IntVector2.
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
	/// Gets a IntVector4 corresponding to the (Y, Y, X, Y) components of this IntVector2.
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
	/// Gets a IntVector4 corresponding to the (Y, Y, Y, X) components of this IntVector2.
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
	/// Gets a IntVector4 corresponding to the (Y, Y, Y, Y) components of this IntVector2.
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
	/// Creates a new IntVector2 from the specified x and y values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public IntVector2(int x, int y)
	{
		X = x;
		Y = y;
	}

	/// <summary>
	/// Creates a new IntVector2 with both X and Y components initialized to the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public IntVector2(int xy)
	{
		X = xy;
		Y = xy;
	}

	/// <summary>
	/// Deconstructs this IntVector2 into its component values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly void Deconstruct(out int x, out int y)
	{
		x = X;
		y = Y;
	}

	/// <summary>
	/// Returns whether this IntVector2 is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is IntVector2 iv)
		{
			return Equals(in iv);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this IntVector2 is equal to the specified IntVector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Equals(in IntVector2 v)
	{
		if (X.Equals(v.X))
		{
			return Y.Equals(v.Y);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this IntVector2 is equal to the specified IntVector2.
	/// </summary>
	bool IEquatable<IntVector2>.Equals(IntVector2 other)
	{
		return Equals(in other);
	}

	/// <summary>
	/// Compares this IntVector2 to the specified object.
	/// </summary>
	readonly int IComparable.CompareTo(object? obj)
	{
		return CompareTo((IntVector2)obj);
	}

	/// <summary>
	/// Compares this vector to the specified IntVector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly int CompareTo(in IntVector2 v)
	{
		int result = X.CompareTo(v.X);
		if (result == 0)
		{
			return Y.CompareTo(v.Y);
		}
		return result;
	}

	/// <summary>
	/// Compares this vector to the specified IntVector2.
	/// </summary>
	int IComparable<IntVector2>.CompareTo(IntVector2 other)
	{
		return CompareTo(in other);
	}

	/// <summary>
	/// Returns the hash code for this IntVector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override readonly int GetHashCode()
	{
		int hash = 17;
		hash = hash * 23 + X.GetHashCode();
		return hash * 23 + Y.GetHashCode();
	}

	/// <summary>
	/// Returns an IntVector2 perpendicular to this IntVector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly IntVector2 Perp()
	{
		return new IntVector2(-Y, X);
	}

	/// <summary>
	/// Returns the result of rotating this IntVector2 an integer number of 90-degree rotations.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly IntVector2 Rotate90(int rotations)
	{
		rotations = Mathx.Wrap(rotations, 0, 3);
		return rotations switch
		{
			1 => new IntVector2(-Y, X), 
			2 => new IntVector2(-X, -Y), 
			3 => new IntVector2(Y, -X), 
			_ => this, 
		};
	}

	/// <summary>
	/// Returns the result of rotating this IntVector2 an integer number of 90-degree rotations around the specified point.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly IntVector2 Rotate90Around(in IntVector2 point, int rotations)
	{
		return (this - point).Rotate90(rotations) + point;
	}

	/// <summary>
	/// Returns the result of this IntVector2 reflected about the specified normal.
	/// </summary>
	public readonly IntVector2 Reflect(in IntVector2 normal)
	{
		int dot = Dot(in normal);
		return new IntVector2(X - 2 * dot * normal.X, Y - 2 * dot * normal.Y);
	}

	/// <summary>
	/// Returns the dot product of this IntVector2 and the specified IntVector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly int Dot(in IntVector2 v)
	{
		return X * v.X + Y * v.Y;
	}

	/// <summary>
	/// Returns the cross product of this IntVector2 and and the specified IntVector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly int Cross(in IntVector2 v)
	{
		return X * v.Y - v.X * Y;
	}

	/// <summary>
	/// Returns the "manhattan" distance from this point IntVector2 to the specified point IntVector2,
	/// which is the distance travelled if you could only move along the axes and not diagonally.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly int ManhattanDistanceTo(in IntVector2 v)
	{
		return Mathx.Abs(X - v.X) + Mathx.Abs(Y - v.Y);
	}

	/// <summary>
	/// Returns the manhattan distance from this point IntVector2 to the specified IntRect.
	/// This will be zero if the IntRect contains this point.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly int ManhattanDistanceTo(in IntRect r)
	{
		return r.ManhattanDistanceTo(this);
	}

	/// <summary>
	/// Returns the string representation of this IntVector2.
	/// </summary>
	public override readonly string ToString()
	{
		return $"{{X={X} ,Y={Y}}}";
	}

	/// <summary>
	/// Returns the string representation of this IntVector2 using the specified formatting.
	/// </summary>
	public readonly string ToString(string format)
	{
		return $"{{X={X.ToString(format)} ,Y={Y.ToString(format)}}}";
	}

	/// <summary>
	/// Returns the string representation of this IntVector2.
	/// </summary>
	public readonly string ToString(IFormatProvider provider)
	{
		return $"{{X={X.ToString(provider)} ,Y={Y.ToString(provider)}}}";
	}

	/// <summary>
	/// Returns the string representation of this IntVector2 using the specified formatting.
	/// </summary>
	public readonly string ToString(string? format, IFormatProvider? provider)
	{
		return $"{{X={X.ToString(format, provider)} ,Y={Y.ToString(format, provider)}}}";
	}

	/// <summary>
	/// Writes this IntVector2 to the specified ObjectText node.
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
			X = s.ReadFromPath<int>(g, "X", ReadFlags.None, null, member);
			Y = s.ReadFromPath<int>(g, "Y", ReadFlags.None, null, member);
			return;
		}
		if (source is OTListNode l)
		{
			X = s.ReadFromPath<int>(l, "0", ReadFlags.None, null, member);
			Y = s.ReadFromPath<int>(l, "1", ReadFlags.None, null, member);
			return;
		}
		throw new DeserializeException("Unable to deserialize an IntVector2 from ObjectText node at path " + source.PathAndPosWithFile + ".");
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<BinarySerializer, BinaryReader>.ReadContentFrom(BinarySerializer s, BinaryReader source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		X = source.ReadInt32();
		Y = source.ReadInt32();
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectBitsSerializer, OBNode>.ReadContentFrom(ObjectBitsSerializer s, OBNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryReader reader = source.GetDataReader();
		X = reader.ReadInt32();
		Y = reader.ReadInt32();
	}

	/// <summary>
	/// Returns an IntVector2 where each component is the minimum of the corresponding components in the specified vectors.
	/// </summary>
	public static IntVector2 Min(in IntVector2 a, in IntVector2 b)
	{
		return new IntVector2(Mathx.Min(a.X, b.X), Mathx.Min(a.Y, b.Y));
	}

	/// <summary>
	/// Returns an IntVector2 where each component is the maximum of the corresponding components in the specified vectors.
	/// </summary>
	public static IntVector2 Max(in IntVector2 a, in IntVector2 b)
	{
		return new IntVector2(Mathx.Max(a.X, b.X), Mathx.Max(a.Y, b.Y));
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector2 Lerp(in IntVector2 from, in IntVector2 to, double t)
	{
		t = Mathx.Min(Mathx.Max(t, 0.0), 1.0);
		return new IntVector2(from.X + (int)((double)(to.X - from.X) * t), from.Y + (int)((double)(to.Y - from.Y) * t));
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector2 UnclampedLerp(in IntVector2 from, in IntVector2 to, float t)
	{
		return new IntVector2(from.X + (int)((float)(to.X - from.X) * t), from.Y + (int)((float)(to.Y - from.Y) * t));
	}

	/// <summary>
	/// Returns an IntVector2 created by rounding the specified Vector2 to the nearest whole numbers.
	/// </summary>
	public static IntVector2 FromRounded(Vector2 v)
	{
		return new IntVector2((int)Mathx.Round(v.X), (int)Mathx.Round(v.Y));
	}

	/// <summary>
	/// Returns whether the specified Vectors are equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator ==(in IntVector2 v1, in IntVector2 v2)
	{
		if (v1.X == v2.X)
		{
			return v1.Y == v2.Y;
		}
		return false;
	}

	static bool IEqualityOperators<IntVector2, IntVector2, bool>.operator ==(IntVector2 left, IntVector2 right)
	{
		return left == right;
	}

	/// <summary>
	/// Returns whether the specified Vectors are not equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator !=(in IntVector2 v1, in IntVector2 v2)
	{
		if (v1.X == v2.X)
		{
			return v1.Y != v2.Y;
		}
		return true;
	}

	static bool IEqualityOperators<IntVector2, IntVector2, bool>.operator !=(IntVector2 left, IntVector2 right)
	{
		return left != right;
	}

	/// <summary>
	/// Returns the summation of the specified vectors.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector2 operator +(in IntVector2 v1, in IntVector2 v2)
	{
		return new IntVector2(v1.X + v2.X, v1.Y + v2.Y);
	}

	static IntVector2 IAdditionOperators<IntVector2, IntVector2, IntVector2>.operator +(IntVector2 left, IntVector2 right)
	{
		return left + right;
	}

	/// <summary>
	/// Adds the specified IntVector2 to this IntVector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator +=(in IntVector2 v)
	{
		X += v.X;
		Y += v.Y;
	}

	/// <summary>
	/// Returns the subtraction of v2 from v1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector2 operator -(in IntVector2 v1, in IntVector2 v2)
	{
		return new IntVector2(v1.X - v2.X, v1.Y - v2.Y);
	}

	static IntVector2 ISubtractionOperators<IntVector2, IntVector2, IntVector2>.operator -(IntVector2 left, IntVector2 right)
	{
		return left - right;
	}

	/// <summary>
	/// Subtracts the specified IntVector2 from this IntVector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator -=(in IntVector2 v)
	{
		X -= v.X;
		Y -= v.Y;
	}

	/// <summary>
	/// Returns the negation of the specified IntVector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector2 operator -(in IntVector2 v)
	{
		return new IntVector2(-v.X, -v.Y);
	}

	static IntVector2 IUnaryNegationOperators<IntVector2, IntVector2>.operator -(IntVector2 value)
	{
		return -value;
	}

	/// <summary>
	/// Returns the component-wise multiplication of the specified IntVector2s.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector2 operator *(in IntVector2 v1, in IntVector2 v2)
	{
		return new IntVector2(v1.X * v2.X, v1.Y * v2.Y);
	}

	static IntVector2 IMultiplyOperators<IntVector2, IntVector2, IntVector2>.operator *(IntVector2 left, IntVector2 right)
	{
		return left * right;
	}

	/// <summary>
	/// Multiplies this IntVector2 by the specified IntVector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator *=(in IntVector2 v)
	{
		X *= v.X;
		Y *= v.Y;
	}

	/// <summary>
	/// Returns the component-wise division of the numerator IntVector2 by the denominator IntVector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector2 operator /(in IntVector2 numerator, in IntVector2 denominator)
	{
		return new IntVector2(numerator.X / denominator.X, numerator.Y / denominator.Y);
	}

	static IntVector2 IDivisionOperators<IntVector2, IntVector2, IntVector2>.operator /(IntVector2 left, IntVector2 right)
	{
		return left / right;
	}

	/// <summary>
	/// Divides this IntVector2 by the specified IntVector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator /=(in IntVector2 v)
	{
		X /= v.X;
		Y /= v.Y;
	}

	/// <summary>
	/// Returns the component-wise modulus of the numerator IntVector2 by the denominator IntVector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector2 operator %(in IntVector2 numerator, in IntVector2 denominator)
	{
		return new IntVector2(numerator.X % denominator.X, numerator.Y % denominator.Y);
	}

	static IntVector2 IModulusOperators<IntVector2, IntVector2, IntVector2>.operator %(IntVector2 left, IntVector2 right)
	{
		return left % right;
	}

	/// <summary>
	/// Modulates this IntVector2 by the specified IntVector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator %=(in IntVector2 v)
	{
		X %= v.X;
		Y %= v.Y;
	}

	/// <summary>
	/// Returns the component-wise multiplication of the specified IntVector2 and factor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector2 operator *(in IntVector2 v, int factor)
	{
		return new IntVector2(v.X * factor, v.Y * factor);
	}

	static IntVector2 IMultiplyOperators<IntVector2, int, IntVector2>.operator *(IntVector2 left, int right)
	{
		return left * right;
	}

	/// <summary>
	/// Multiplies this IntVector2 by the specified factor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator *=(int f)
	{
		X *= f;
		Y *= f;
	}

	/// <summary>
	/// Returns the component-wise multiplication of the specified factor and IntVector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector2 operator *(int factor, in IntVector2 v)
	{
		return new IntVector2(factor * v.X, factor * v.Y);
	}

	/// <summary>
	/// Returns the component-wise division of the specified IntVector2 numerator by the specified denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector2 operator /(in IntVector2 numerator, int denominator)
	{
		return new IntVector2(numerator.X / denominator, numerator.Y / denominator);
	}

	static IntVector2 IDivisionOperators<IntVector2, int, IntVector2>.operator /(IntVector2 left, int right)
	{
		return left / right;
	}

	/// <summary>
	/// Divides this IntVector2 by the specified denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator /=(int f)
	{
		X /= f;
		Y /= f;
	}

	/// <summary>
	/// Returns the component-wise division of the specified numerator by the specified IntVector2 denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector2 operator /(int numerator, in IntVector2 denominator)
	{
		return new IntVector2(numerator / denominator.X, numerator / denominator.Y);
	}

	/// <summary>
	/// Returns the component-wise modulus of the specified IntVector2 numerator by the specified denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector2 operator %(in IntVector2 numerator, int denominator)
	{
		return new IntVector2(numerator.X % denominator, numerator.Y % denominator);
	}

	static IntVector2 IModulusOperators<IntVector2, int, IntVector2>.operator %(IntVector2 left, int right)
	{
		return left % right;
	}

	/// <summary>
	/// Modulates this IntVector2 by the specified denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator %=(int f)
	{
		X %= f;
		Y %= f;
	}

	/// <summary>
	/// Returns the component-wise modulus of the specified numerator by the specified IntVector2 denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntVector2 operator %(int numerator, in IntVector2 denominator)
	{
		return new IntVector2(numerator % denominator.X, numerator % denominator.Y);
	}

	/// <summary>
	/// Explicitly converts a PointF to an IntVector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator IntVector2(in PointF p)
	{
		return new IntVector2((int)p.X, (int)p.Y);
	}

	/// <summary>
	/// Implicitly converts a Point to an IntVector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator IntVector2(in Point p)
	{
		return new IntVector2(p.X, p.Y);
	}

	/// <summary>
	/// Explicitly converts a SizeF to an IntVector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator IntVector2(in SizeF s)
	{
		return new IntVector2((int)s.Width, (int)s.Height);
	}

	/// <summary>
	/// Implicitly converts a Size to an IntVector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator IntVector2(in Size s)
	{
		return new IntVector2(s.Width, s.Height);
	}

	/// <summary>
	/// Implicitly converts an IntVector2 to a PointF.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator PointF(in IntVector2 v)
	{
		return new PointF(v.X, v.Y);
	}

	/// <summary>
	/// Implicitly converts an IntVector2 to a Point.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Point(in IntVector2 v)
	{
		return new Point(v.X, v.Y);
	}

	/// <summary>
	/// Implicitly converts an IntVector2 to a SizeF.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator SizeF(in IntVector2 v)
	{
		return new SizeF(v.X, v.Y);
	}

	/// <summary>
	/// Implicitly converts an IntVector2 to a Size.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Size(in IntVector2 v)
	{
		return new Size(v.X, v.Y);
	}

	/// <summary>
	/// Implicitly converts an IntVector2 to a Vector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Vector2(in IntVector2 v)
	{
		return new Vector2(v.X, v.Y);
	}

	/// <summary>
	/// Explicitly converts a Vector2 to an IntVector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator IntVector2(in Vector2 v)
	{
		return new IntVector2((int)v.X, (int)v.Y);
	}

	/// <summary>
	/// Implicitly converts an IntVector2 to a tuple.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator (int X, int Y)(in IntVector2 v)
	{
		return (X: v.X, Y: v.Y);
	}

	/// <summary>
	/// Implicitly converts a tuple to an IntVector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator IntVector2(in (int X, int Y) tuple)
	{
		return new IntVector2(tuple.X, tuple.Y);
	}

	/// <summary>
	/// Implicitly converts an IntVector2 to a TVector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator TVector2<int>(in IntVector2 v)
	{
		return new TVector2<int>(v.X, v.Y);
	}

	/// <summary>
	/// Implicitly converts a TVector2 to an IntVector2.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator IntVector2(in TVector2<int> v)
	{
		return new IntVector2(v.X, v.Y);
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
		return this;
	}
}
