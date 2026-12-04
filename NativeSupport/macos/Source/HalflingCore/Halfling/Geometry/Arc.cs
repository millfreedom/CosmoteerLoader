using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using Halfling.Developer.Editing;
using Halfling.ObjectBits;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.Binary;
using Halfling.Serialization.ObjectBits;
using Halfling.Serialization.ObjectText;

namespace Halfling.Geometry;

/// <summary>
/// Stores the direction and width of an arc in 2-dimensional space.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
public struct Arc : IEquatable<Arc>, IComparable, IComparable<Arc>, IFormattable, IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IBinarySerializable, IBaseSerializable<BinarySerializer, BinaryWriter>, IObjectBitsSerializable, IBaseSerializable<ObjectBitsSerializer, OBNode>, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>, IBinaryContentDeserializable, IBaseContentDeserializable<BinarySerializer, BinaryReader>, IObjectBitsContentDeserializable, IBaseContentDeserializable<ObjectBitsSerializer, OBNode>
{
	public static readonly Arc Zero = new Arc(Direction.Zero, Angle.Zero);

	public static readonly Arc ThreeSixty = new Arc(Direction.Zero, Angle.ThreeSixty);

	[Serialize(InheritMember = true)]
	[PortableHash]
	[Editable]
	public Direction NearEdge;

	[Serialize(InheritMember = true)]
	[PortableHash]
	[Editable]
	public Angle Width;

	/// <summary>
	/// Gets the far edge of this Arc.
	/// </summary>
	public readonly Direction FarEdge
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return NearEdge + Width;
		}
	}

	/// <summary>
	/// Gets the center direciton of this Arc.
	/// </summary>
	public readonly Direction Center
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return NearEdge + (float)Width / 2f;
		}
	}

	/// <summary>
	/// Creates a new Arc initialized to the specified values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Arc(Direction nearEdge, Angle width)
	{
		NearEdge = nearEdge;
		Width = width;
	}

	/// <summary>
	/// Returns whether this Arc is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is Arc a)
		{
			return Equals(in a);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Arc is equal to the specified Arc.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Equals(in Arc a)
	{
		if (NearEdge.Equals(a.NearEdge))
		{
			return Width.Equals(a.Width);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Arc is equal to the specified Arc.
	/// </summary>
	bool IEquatable<Arc>.Equals(Arc other)
	{
		return Equals(in other);
	}

	/// <summary>
	/// Compares this Arc to the specified object.
	/// </summary>
	readonly int IComparable.CompareTo(object? obj)
	{
		return CompareTo((Arc)obj);
	}

	/// <summary>
	/// Compares this Arc to the specified Arc.
	/// </summary>
	public readonly int CompareTo(in Arc a)
	{
		if ((float)NearEdge > (float)a.NearEdge)
		{
			return 1;
		}
		if ((float)NearEdge < (float)a.NearEdge)
		{
			return -1;
		}
		if ((float)Width > (float)a.Width)
		{
			return 1;
		}
		if ((float)Width < (float)a.Width)
		{
			return -1;
		}
		return 0;
	}

	/// <summary>
	/// Compares this Arc to the specified Arc.
	/// </summary>
	int IComparable<Arc>.CompareTo(Arc other)
	{
		return CompareTo(in other);
	}

	/// <summary>
	/// Returns the hash code for this Arc.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override readonly int GetHashCode()
	{
		int hash = 17;
		hash = hash * 23 + NearEdge.GetHashCode();
		return hash * 23 + Width.GetHashCode();
	}

	/// <summary>
	/// Returns the result of rotating this Arc by the specified angle.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Arc Rotate(float radians)
	{
		return new Arc(NearEdge + radians, Width);
	}

	/// <summary>
	/// Returns whether this Arc contains the specified Direction.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Contains(Direction d)
	{
		if ((float)Width >= (float)Math.PI * 2f)
		{
			return true;
		}
		return (float)NearEdge.PositiveAngleTo(d) < (float)Width;
	}

	/// <summary>
	/// Returns whether this Arc contains the specified Arc.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Contains(in Arc a)
	{
		if ((float)Width >= (float)Math.PI * 2f)
		{
			return true;
		}
		float angleToNearEdge = NearEdge.PositiveAngleTo(a.NearEdge);
		return angleToNearEdge + (float)a.Width <= (float)Width;
	}

	/// <summary>
	/// Returns the specified Direction or, if this Arc does not contain the specified Direction, the edge closest to the specified Direction.
	/// </summary>
	public readonly Direction ClampDirection(Direction d)
	{
		if (Contains(d))
		{
			return d;
		}
		float dist1 = NearEdge.AngularDistanceTo(d);
		float dist2 = FarEdge.AngularDistanceTo(d);
		if (!(dist1 < dist2))
		{
			return FarEdge;
		}
		return NearEdge;
	}

	/// <summary>
	/// Returns whether this Arc shares any angles in common with the specified other Arc.
	/// </summary>
	public readonly bool IntersectsWith(in Arc a)
	{
		if (!Contains(a.NearEdge))
		{
			return a.Contains(NearEdge);
		}
		return true;
	}

	/// <summary>
	/// Returns the intersection of this Arc and the specified Arc, or null if no intersection exists.
	/// It is possible for there to actually be two intersections between the arcs, in which case only one of the intersections will be returned.
	/// </summary>
	public readonly Arc? FindIntersection(in Arc a)
	{
		if ((float)Width >= (float)Math.PI * 2f)
		{
			return a;
		}
		if ((float)a.Width >= (float)Math.PI * 2f)
		{
			return this;
		}
		if (Contains(a.NearEdge))
		{
			return new Arc(a.NearEdge, Mathx.Min(a.Width, a.NearEdge.PositiveAngleTo(FarEdge)));
		}
		if (a.Contains(NearEdge))
		{
			return new Arc(NearEdge, Mathx.Min(Width, NearEdge.PositiveAngleTo(a.FarEdge)));
		}
		return null;
	}

	/// <summary>
	/// Outputs the intersections, if any, of this Arc and the specified Arc.
	/// It is possible for there to actually be two intersections between the arcs, which is why this overload of FindIntersections exists.
	/// </summary>
	/// <param name="intersection1">The first intersection found, if any.</param>
	/// <param name="intersection2">The second intersection found, if any.</param>
	/// <returns>True if there is at least one intersection.</returns>
	public readonly bool FindIntersection(in Arc a, out Arc? intersection1, out Arc? intersection2)
	{
		if ((float)Width >= (float)Math.PI * 2f)
		{
			intersection1 = a;
			intersection2 = null;
			return true;
		}
		if ((float)a.Width >= (float)Math.PI * 2f)
		{
			intersection1 = this;
			intersection2 = null;
			return true;
		}
		if (Contains(a.NearEdge))
		{
			intersection1 = new Arc(a.NearEdge, Mathx.Min(a.Width, a.NearEdge.PositiveAngleTo(FarEdge)));
			if (NearEdge != a.NearEdge && a.Contains(NearEdge))
			{
				intersection2 = new Arc(NearEdge, Mathx.Min(Width, NearEdge.PositiveAngleTo(a.FarEdge)));
			}
			else
			{
				intersection2 = null;
			}
			return true;
		}
		if (a.Contains(NearEdge))
		{
			intersection1 = new Arc(NearEdge, Mathx.Min(Width, NearEdge.PositiveAngleTo(a.FarEdge)));
			intersection2 = null;
			return true;
		}
		intersection1 = null;
		intersection2 = null;
		return false;
	}

	/// <summary>
	/// Returns a version of this Arc whose Width is positive.
	/// </summary>
	public readonly Arc Regularize()
	{
		if ((float)Width < 0f)
		{
			return new Arc(FarEdge, 0f - (float)Width);
		}
		return this;
	}

	/// <summary>
	/// Returns the string representation of this Arc.
	/// </summary>
	public override readonly string ToString()
	{
		return $"{{NearEdge={NearEdge}, Width={Width}}}";
	}

	/// <summary>
	/// Returns the string representation of this Arc using the specified formatting.
	/// </summary>
	public readonly string ToString(string format)
	{
		return $"{{NearEdge={NearEdge.ToString(format)}, Width={Width.ToString(format)}}}";
	}

	/// <summary>
	/// Returns the string representation of this Arc.
	/// </summary>
	public readonly string ToString(IFormatProvider provider)
	{
		return $"{{NearEdge={NearEdge.ToString(provider)}, Width={Width.ToString(provider)}}}";
	}

	/// <summary>
	/// Returns the string representation of this Arc using the specified formatting.
	/// </summary>
	public readonly string ToString(string? format, IFormatProvider? provider)
	{
		return $"{{NearEdge={NearEdge.ToString(format, provider)}, Width={Width.ToString(format, provider)}}}";
	}

	/// <summary>
	/// Writes this object to the specified ObjectText node.
	/// </summary>
	readonly void IBaseSerializable<ObjectTextSerializer, IOTNode>.WriteTo(ObjectTextSerializer s, IOTNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (node is OTListNode)
		{
			s.WriteToPath(node, "0", NearEdge, WriteFlags.None, null, member);
			s.WriteToPath(node, "1", Width, WriteFlags.None, null, member);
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
		writer.Write(NearEdge);
		writer.Write(Width);
	}

	/// <summary>
	/// Writes this object to the specified ObjectBits node.
	/// </summary>
	readonly void IBaseSerializable<ObjectBitsSerializer, OBNode>.WriteTo(ObjectBitsSerializer s, OBNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryWriter writer = node.GetDataWriter();
		writer.Write(NearEdge);
		writer.Write(Width);
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectTextSerializer, IOTNode>.ReadContentFrom(ObjectTextSerializer s, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (source is OTGroupNode g)
		{
			NearEdge = s.ReadFromPath<Direction>(g, "NearEdge", ReadFlags.None, null, member);
			Width = s.ReadFromPath<Angle>(g, "Width", ReadFlags.None, null, member);
			return;
		}
		if (source is OTListNode l)
		{
			NearEdge = s.ReadFromPath<Direction>(l, "0", ReadFlags.None, null, member);
			Width = s.ReadFromPath<Angle>(l, "1", ReadFlags.None, null, member);
			return;
		}
		throw new DeserializeException("Unable deserialize an Arc from the node at path " + source.PathAndPosWithFile + ".");
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<BinarySerializer, BinaryReader>.ReadContentFrom(BinarySerializer s, BinaryReader source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		NearEdge = new Direction(source.ReadSingle());
		Width = source.ReadSingle();
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectBitsSerializer, OBNode>.ReadContentFrom(ObjectBitsSerializer s, OBNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryReader reader = source.GetDataReader();
		NearEdge = new Direction(reader.ReadSingle());
		Width = reader.ReadSingle();
	}

	/// <summary>
	/// Returns a new Arc with the specified center direction and angular width.
	/// </summary>
	public static Arc CenteredOn(Direction centerDirection, Angle width)
	{
		return new Arc(centerDirection - (float)width / 2f, width);
	}

	/// <summary>
	/// Returns a new Arc created from the specified near and far edge directions.
	/// </summary>
	public static Arc FromEdges(Direction nearEdge, Direction farEdge)
	{
		return new Arc(nearEdge, nearEdge.PositiveAngleTo(farEdge));
	}

	/// <summary>
	/// Returns the Arc between the tangents created between the specified point and circle.
	/// Returns null if the specified point is inside the specified circle.
	/// </summary>
	public static Arc? FromCircleTangents(in Vector2 point, in Circle circle)
	{
		Vector2 delta = circle.Center - point;
		float length = delta.Length;
		if (length < circle.Radius)
		{
			return null;
		}
		float theta = Mathx.Asin(circle.Radius / length);
		Direction dir = delta.Direction;
		return new Arc(dir - theta, theta * 2f);
	}

	/// <summary>
	/// Returns the tangent created between the specified point and the "near" edge of the specified circle.
	/// Returns null if the specified point is inside the specified circle.
	/// </summary>
	public static Direction? GetNearEdgeTangent(in Vector2 point, in Circle circle)
	{
		Vector2 delta = circle.Center - point;
		float length = delta.Length;
		if (length < circle.Radius)
		{
			return null;
		}
		float theta = Mathx.Asin(circle.Radius / length);
		Direction dir = delta.Direction;
		return dir - theta;
	}

	/// <summary>
	/// Returns the tangent created between the specified point and the "near" edge of the specified circle.
	/// Returns null if the specified point is inside the specified circle.
	/// </summary>
	public static Direction? GetFarEdgeTangent(in Vector2 point, in Circle circle)
	{
		Vector2 delta = circle.Center - point;
		float length = delta.Length;
		if (length < circle.Radius)
		{
			return null;
		}
		float theta = Mathx.Asin(circle.Radius / length);
		Direction dir = delta.Direction;
		return dir + theta;
	}

	/// <summary>
	/// Returns the smallest Arc that contains the specified Arcs.
	/// </summary>
	public static Arc BoundArcs(in Arc arc1, in Arc arc2)
	{
		if ((float)arc1.NearEdge.PositiveAngleTo(arc2.NearEdge) <= (float)arc1.Width)
		{
			if ((float)arc1.NearEdge.PositiveAngleTo(arc2.FarEdge) <= (float)arc1.Width)
			{
				return arc1;
			}
			return FromEdges(arc1.NearEdge, arc2.FarEdge);
		}
		if ((float)arc2.NearEdge.PositiveAngleTo(arc1.NearEdge) <= (float)arc2.Width)
		{
			if ((float)arc2.NearEdge.PositiveAngleTo(arc1.FarEdge) <= (float)arc2.Width)
			{
				return arc2;
			}
			return FromEdges(arc2.NearEdge, arc1.FarEdge);
		}
		Arc candidate1 = FromEdges(arc1.NearEdge, arc2.FarEdge);
		Arc candidate2 = FromEdges(arc2.NearEdge, arc1.FarEdge);
		if (!((float)candidate1.Width <= (float)candidate2.Width))
		{
			return candidate2;
		}
		return candidate1;
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	public static Arc Lerp(in Arc from, in Arc to, float t)
	{
		return new Arc(Direction.Lerp(from.NearEdge, to.NearEdge, t), Angle.Lerp(from.Width, to.Width, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	public static Arc EaseIn(in Arc from, in Arc to, float t)
	{
		return new Arc(Direction.EaseIn(from.NearEdge, to.NearEdge, t), Angle.EaseIn(from.Width, to.Width, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	public static Arc EaseOut(in Arc from, in Arc to, float t)
	{
		return new Arc(Direction.EaseOut(from.NearEdge, to.NearEdge, t), Angle.EaseOut(from.Width, to.Width, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	public static Arc EaseInOut(in Arc from, in Arc to, float t)
	{
		return new Arc(Direction.EaseInOut(from.NearEdge, to.NearEdge, t), Angle.EaseInOut(from.Width, to.Width, t));
	}

	/// <summary>
	/// Returns whether the specified Arcs are equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator ==(in Arc a1, in Arc a2)
	{
		if (a1.NearEdge == a2.NearEdge)
		{
			return a1.Width == a2.Width;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified Arcs are not equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator !=(in Arc a1, in Arc a2)
	{
		if (!(a1.NearEdge != a2.NearEdge))
		{
			return a1.Width != a2.Width;
		}
		return true;
	}
}
