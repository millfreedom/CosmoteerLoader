using System;
using System.Collections.Generic;
using System.IO;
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

namespace Halfling.Geometry;

/// <summary>
/// Stores the coordinates of a particular pointy-topped hex on a "horizontal" hex grid using an "axial" coordinate system.
/// A 3rd implicit Z coordinate is automatically computed for use in algorithms that require a "cube" coordinate system.
/// </summary>
/// <remarks>
/// The coordinate system used and most of the hex algorithms in this class are taken from http://www.redblobgames.com/grids/hexagons/
/// </remarks>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
public struct HHex : IEquatable<HHex>, IComparable, IComparable<HHex>, IEditable, IFormattable, IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IBinarySerializable, IBaseSerializable<BinarySerializer, BinaryWriter>, IObjectBitsSerializable, IBaseSerializable<ObjectBitsSerializer, OBNode>, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>, IBinaryContentDeserializable, IBaseContentDeserializable<BinarySerializer, BinaryReader>, IObjectBitsContentDeserializable, IBaseContentDeserializable<ObjectBitsSerializer, OBNode>
{
	public static HHex Zero = default;

	public static HHex E = new HHex(1, 0);

	public static HHex NE = new HHex(1, -1);

	public static HHex NW = new HHex(0, -1);

	public static HHex W = new HHex(-1, 0);

	public static HHex SW = new HHex(-1, 1);

	public static HHex SE = new HHex(0, 1);

	/// <summary>
	/// The first "axial" coordinate representing the cell location.
	/// </summary>
	[Serialize(InheritMember = true)]
	[PortableHash]
	public int Q;

	/// <summary>
	/// The second "axial" coordinate representing the cell location.
	/// </summary>
	[Serialize(InheritMember = true)]
	[PortableHash]
	public int R;

	/// <summary>
	/// Gets or sets the offset type to use when no type is explicitly specified.
	/// </summary>
	public static HexOffsetType DefaultOffsetType { get; set; } = HexOffsetType.Odd;

	/// <summary>
	/// The first "cube" coordinate representing the cell location.
	/// </summary>
	public readonly int CubeX
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Q;
		}
	}

	/// <summary>
	/// The second "cube" coordinate representing the cell location.
	/// </summary>
	public readonly int CubeY
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return -Q - R;
		}
	}

	/// <summary>
	/// The third "cube" coordinate representing the cell location.
	/// </summary>
	public readonly int CubeZ
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return R;
		}
	}

	/// <summary>
	/// Initializes a new HHex to the specified values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public HHex(int q, int r)
	{
		Q = q;
		R = r;
	}

	/// <summary>
	/// Deconstructs this HHex into its constituent Q and R "axial" coordinate values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly void Deconstruct(out int q, out int r)
	{
		q = Q;
		r = R;
	}

	/// <summary>
	/// Deconstructs this HHex into its constituent CubeX, CubeY, and CubeZ "cube" coordinate values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly void Deconstruct(out int cubeX, out int cubeY, out int cubeZ)
	{
		cubeX = CubeX;
		cubeY = CubeY;
		cubeZ = CubeZ;
	}

	/// <summary>
	/// Returns whether this HHex is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is HHex hhex)
		{
			return Equals(in hhex);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this HHex is equal to the specified HHex.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Equals(in HHex hc)
	{
		if (Q.Equals(hc.Q))
		{
			return R.Equals(hc.R);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this HHex is equal to the specified HHex.
	/// </summary>
	bool IEquatable<HHex>.Equals(HHex other)
	{
		return Equals(in other);
	}

	/// <summary>
	/// Returns the hash code for this particular HHex.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override readonly int GetHashCode()
	{
		return HashCode.Combine(Q, R);
	}

	/// <summary>
	/// Compares this HHex to the specified object.
	/// </summary>
	readonly int IComparable.CompareTo(object? obj)
	{
		return CompareTo((HHex)obj);
	}

	/// <summary>
	/// Compares this HHex to the specified HHex.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly int CompareTo(in HHex hc)
	{
		int result = Q.CompareTo(hc.Q);
		if (result != 0)
		{
			return result;
		}
		return R.CompareTo(hc.R);
	}

	/// <summary>
	/// Compares this HHex to the specified HHex.
	/// </summary>
	int IComparable<HHex>.CompareTo(HHex other)
	{
		return CompareTo(in other);
	}

	/// <summary>
	/// Returns a string description of this HHex using "axial" coordinates.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override readonly string ToString()
	{
		return $"({Q}, {R})";
	}

	/// <summary>
	/// Returns the string representation of this HHex using the specified formatting.
	/// </summary>
	public readonly string ToString(string format)
	{
		return $"({Q.ToString(format)}, {R.ToString(format)})";
	}

	/// <summary>
	/// Returns the string representation of this HHex.
	/// </summary>
	public readonly string ToString(IFormatProvider provider)
	{
		return $"({Q.ToString(provider)}, {R.ToString(provider)})";
	}

	/// <summary>
	/// Returns the string representation of this HHex using the specified formatting.
	/// </summary>
	public readonly string ToString(string? format, IFormatProvider? provider)
	{
		return $"({Q.ToString(format, provider)}, {R.ToString(format, provider)})";
	}

	/// <summary>
	/// Returns the number of steps between this HHex and the specified HHex.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly int DistanceTo(in HHex hc)
	{
		int dx = CubeX - hc.CubeX;
		int dy = CubeY - hc.CubeY;
		int dz = CubeZ - hc.CubeZ;
		return (Mathx.Abs(dx) + Mathx.Abs(dy) + Mathx.Abs(dz)) / 2;
	}

	/// <summary>
	/// Returns whether this HHex is directly adjacent to the specified HHex.
	/// Returns false if they are the exact same coordinate or they are more than one unit distant.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsNeighborOf(in HHex hc)
	{
		return DistanceTo(in hc) == 1;
	}

	/// <summary>
	/// Returns all of the neighbors that lie in the specified directions.
	/// </summary>
	public readonly IEnumerable<HHex> GetNeighbors(HHexDirection neighbors = HHexDirection.All)
	{
		if ((neighbors & HHexDirection.E) != 0)
		{
			yield return GetAtDirection(HHexDirection.E);
		}
		if ((neighbors & HHexDirection.NE) != 0)
		{
			yield return GetAtDirection(HHexDirection.NE);
		}
		if ((neighbors & HHexDirection.NW) != 0)
		{
			yield return GetAtDirection(HHexDirection.NW);
		}
		if ((neighbors & HHexDirection.W) != 0)
		{
			yield return GetAtDirection(HHexDirection.W);
		}
		if ((neighbors & HHexDirection.SW) != 0)
		{
			yield return GetAtDirection(HHexDirection.SW);
		}
		if ((neighbors & HHexDirection.SE) != 0)
		{
			yield return GetAtDirection(HHexDirection.SE);
		}
	}

	/// <summary>
	/// Returns all of the hexes that are at least 'min' steps away and at most 'max'
	/// steps away from this HHex.
	/// </summary>
	public readonly IEnumerable<HHex> GetInRange(int min, int max)
	{
		if (min < 0)
		{
			throw new ArgumentOutOfRangeException("min");
		}
		if (max < 0)
		{
			throw new ArgumentOutOfRangeException("max");
		}
		if (min > 0)
		{
			for (int dx = -max; dx <= max; dx++)
			{
				for (int dy = Mathx.Max(-max, -dx - max); dy <= Mathx.Min(max, -dx + max); dy++)
				{
					int dz = -dx - dy;
					if (Mathx.Abs(dx) >= min || Mathx.Abs(dy) >= min || Mathx.Abs(dz) >= min)
					{
						yield return new HHex(Q + dx, R + dz);
					}
				}
			}
			yield break;
		}
		for (int dx = -max; dx <= max; dx++)
		{
			for (int dy = Mathx.Max(-max, -dx - max); dy <= Mathx.Min(max, -dx + max); dy++)
			{
				int dz2 = -dx - dy;
				yield return new HHex(Q + dx, R + dz2);
			}
		}
	}

	/// <summary>
	/// Returns all of the hexes that are at most 'max' steps away from this HHex.
	/// </summary>
	public readonly IEnumerable<HHex> GetInRange(int max)
	{
		for (int dx = -max; dx <= max; dx++)
		{
			for (int dy = Mathx.Max(-max, -dx - max); dy <= Mathx.Min(max, -dx + max); dy++)
			{
				int dz = -dx - dy;
				yield return new HHex(Q + dx, R + dz);
			}
		}
	}

	/// <summary>
	/// Returns the HHex that lies one step in the specified direction.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly HHex GetAtDirection(HHexDirection dir)
	{
		return dir switch
		{
			HHexDirection.E => this + E, 
			HHexDirection.NE => this + NE, 
			HHexDirection.NW => this + NW, 
			HHexDirection.W => this + W, 
			HHexDirection.SW => this + SW, 
			HHexDirection.SE => this + SE, 
			_ => throw new ArgumentException("The specified direction '" + dir.ToString() + "' is not valid."), 
		};
	}

	/// <summary>
	/// Returns the hexes creating the straightest path from this HHex
	/// to the specified HHex.
	/// </summary>
	/// <param name="includeStart">If true, this hex will be the first returned.</param>
	/// <param name="includeEnd">If true, the specified hex will be the last returned.</param>
	public readonly IEnumerable<HHex> GetStraightPathTo(HHex hex, bool includeStart = false, bool includeEnd = true)
	{
		if (hex == this)
		{
			if (includeStart)
			{
				yield return this;
			}
			yield break;
		}
		int d = DistanceTo(in hex);
		int start = ((!includeStart) ? 1 : 0);
		int end = (includeEnd ? d : (d - 1));
		for (int i = start; i <= end; i++)
		{
			float t = (float)i / (float)d;
			float q = Mathx.Lerp((float)Q, (float)hex.Q, t);
			float r = Mathx.Lerp((float)R, (float)hex.R, t);
			yield return RoundFromFloats(q, r);
		}
	}

	/// <summary>
	/// Returns the result of rotating this HHex by the specified number of 60-degree clockwise rotations.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly HHex Rotate(int rotations)
	{
		rotations = Mathx.Wrap(rotations, 0, 5);
		return rotations switch
		{
			0 => this, 
			1 => new HHex(-CubeZ, -CubeY), 
			2 => new HHex(CubeY, CubeX), 
			3 => new HHex(-CubeX, -CubeZ), 
			4 => new HHex(CubeZ, CubeY), 
			5 => new HHex(-CubeY, -CubeX), 
			_ => throw new Exception("Internal error."), 
		};
	}

	/// <summary>
	/// Returns the result of rotating this HHex around the specified HHex by the specified number of 60-degree clockwise rotations.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly HHex RotateAround(in HHex hex, int rotations)
	{
		return (this - hex).Rotate(rotations) + hex;
	}

	/// <summary>
	/// Returns "offset" style coordinates equivalent to this HHex.
	/// </summary>
	/// <param name="offsetType">Whether even or odd rows are offset, or null to use HHex.DefaultOffsetType.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly IntVector2 ToOffset(HexOffsetType? offsetType = null)
	{
		HexOffsetType t = offsetType ?? DefaultOffsetType;
		return t switch
		{
			HexOffsetType.Odd => new IntVector2(CubeX + (CubeZ - (CubeZ & 1)) / 2, CubeZ), 
			HexOffsetType.Even => new IntVector2(CubeX + (CubeZ + (CubeZ & 1)) / 2, CubeZ), 
			_ => throw new ArgumentOutOfRangeException("offsetType", t, null), 
		};
	}

	/// <summary>
	/// Returns the floating-point location of this HHex assuming that the (0,0,0)
	/// hex is centered on point (0,0) and that the diameter (corner-to-corner)
	/// of a hex is 1.0.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector2 ToPoint()
	{
		return new Vector2(0.8660254f * ((float)Q + (float)R / 2f), 0.75f * (float)R);
	}

	/// <summary>
	/// Returns the floating-point locations of the six corners of this HHex.
	/// Assumes that the (0,0,0) hex is centered on point (0,0) and that the diameter
	/// (corner-to-corner) of a hex is 1.0.
	/// </summary>
	public readonly IEnumerable<Vector2> GetCorners()
	{
		Vector2 center = ToPoint();
		for (int i = 0; i < 6; i++)
		{
			float a = (float)i * ((float)Math.PI * 2f) / 6f - (float)Math.PI / 2f;
			yield return center + Vector2.FromAngle(a) / 2f;
		}
	}

	/// <summary>
	/// Returns the floating-point edge segments of the six sides of this HHex.
	/// Assumes that the (0,0,0) hex is centered on point (0,0) and that the diameter
	/// (corner-to-corner) of a hex is 1.0.
	/// </summary>
	public readonly IEnumerable<Segment> GetEdges()
	{
		Vector2 center = ToPoint();
		Vector2 p1 = center + Vector2.FromAngle(3.6651917f) / 2f;
		for (int i = 0; i < 6; i++)
		{
			float a2 = (float)i * ((float)Math.PI * 2f) / 6f - (float)Math.PI / 2f;
			Vector2 p2 = center + Vector2.FromAngle(a2) / 2f;
			yield return new Segment(in p1, in p2);
			p1 = p2;
		}
	}

	/// <summary>
	/// Returns the floating-point edge segment of this HHex at that specified direction.
	/// </summary>
	public readonly Segment GetEdge(HHexDirection dir)
	{
		int i = dir switch
		{
			HHexDirection.E => 1, 
			HHexDirection.NE => 0, 
			HHexDirection.NW => 5, 
			HHexDirection.W => 4, 
			HHexDirection.SW => 3, 
			HHexDirection.SE => 2, 
			_ => throw new ArgumentOutOfRangeException("dir", dir, null), 
		};
		Vector2 center = ToPoint();
		float a1 = (float)i * ((float)Math.PI * 2f) / 6f - (float)Math.PI / 2f;
		float a2 = (float)((i + 1) % 6) * ((float)Math.PI * 2f) / 6f - (float)Math.PI / 2f;
		return new Segment(center + Vector2.FromAngle(a1) / 2f, center + Vector2.FromAngle(a2) / 2f);
	}

	/// <summary>
	/// Writes this IntVector2 to the specified ObjectText node.
	/// </summary>
	readonly void IBaseSerializable<ObjectTextSerializer, IOTNode>.WriteTo(ObjectTextSerializer s, IOTNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (node is OTListNode)
		{
			s.WriteToPath(node, "0", Q, WriteFlags.None, null, member);
			s.WriteToPath(node, "1", R, WriteFlags.None, null, member);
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
		writer.Write(Q);
		writer.Write(R);
	}

	/// <summary>
	/// Writes this object to the specified ObjectBits node.
	/// </summary>
	readonly void IBaseSerializable<ObjectBitsSerializer, OBNode>.WriteTo(ObjectBitsSerializer s, OBNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryWriter writer = node.GetDataWriter();
		writer.Write(Q);
		writer.Write(R);
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectTextSerializer, IOTNode>.ReadContentFrom(ObjectTextSerializer s, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (source is OTGroupNode g)
		{
			Q = s.ReadFromPath<int>(g, "Q", ReadFlags.None, null, member);
			R = s.ReadFromPath<int>(g, "R", ReadFlags.None, null, member);
			return;
		}
		if (source is OTListNode l)
		{
			Q = s.ReadFromPath<int>(l, "0", ReadFlags.None, null, member);
			R = s.ReadFromPath<int>(l, "1", ReadFlags.None, null, member);
			return;
		}
		throw new DeserializeException("Unable to deserialize an XHex from ObjectText node at path " + source.PathAndPosWithFile + ".");
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<BinarySerializer, BinaryReader>.ReadContentFrom(BinarySerializer s, BinaryReader source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		Q = source.ReadInt32();
		R = source.ReadInt32();
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectBitsSerializer, OBNode>.ReadContentFrom(ObjectBitsSerializer s, OBNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryReader reader = source.GetDataReader();
		Q = reader.ReadInt32();
		R = reader.ReadInt32();
	}

	/// <summary>
	/// Returns an HHex that is equivalent to the specified "offset" style coordinates.
	/// </summary>
	/// <param name="offsetType">Whether even or odd rows are offset, or null to use HHex.DefaultOffsetType.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static HHex FromOffset(in IntVector2 offsetCoord, HexOffsetType? offsetType = null)
	{
		HexOffsetType t = offsetType ?? DefaultOffsetType;
		return t switch
		{
			HexOffsetType.Odd => new HHex(offsetCoord.X - (offsetCoord.Y - (offsetCoord.Y & 1)) / 2, offsetCoord.Y), 
			HexOffsetType.Even => new HHex(offsetCoord.X - (offsetCoord.Y + (offsetCoord.Y & 1)) / 2, offsetCoord.Y), 
			_ => throw new ArgumentOutOfRangeException("offsetType", t, null), 
		};
	}

	/// <summary>
	/// Returns the HHex that contains the specified floating-point location assuming that the (0,0,0)
	/// hex is centered on point (0,0) and that the diameter (corner-to-corner) of a hex is 1.0.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static HHex FromPoint(in Vector2 point)
	{
		float q = (point.X * 0.57735026f - point.Y / 3f) * 2f;
		float r = point.Y * 1.3333334f;
		return RoundFromFloats(q, r);
	}

	/// <summary>
	/// Rounds a hex defined by the specified floating-point axial coordinates to the nearest integer HHex.
	/// </summary>
	public static HHex RoundFromFloats(float q, float r)
	{
		float y = 0f - q - r;
		float rx = Mathx.Round(q);
		float ry = Mathx.Round(y);
		float rz = Mathx.Round(r);
		float xDiff = Mathx.Abs(rx - q);
		float yDiff = Mathx.Abs(ry - y);
		float zDiff = Mathx.Abs(rz - r);
		if (xDiff > yDiff && xDiff > zDiff)
		{
			rx = 0f - ry - rz;
		}
		else if (zDiff > yDiff)
		{
			rz = 0f - rx - ry;
		}
		return new HHex((int)rx, (int)rz);
	}

	/// <summary>
	/// Returns whether this HHex is equal to the specified HHex.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator ==(in HHex left, HHex right)
	{
		if (left.Q == right.Q)
		{
			return left.R == right.R;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this HHex is not equal to the specified HHex.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator !=(in HHex left, in HHex right)
	{
		if (left.Q == right.Q)
		{
			return left.R != right.R;
		}
		return true;
	}

	/// <summary>
	/// Flips the specified HHex around the origin.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static HHex operator -(in HHex hex)
	{
		return new HHex(-hex.Q, -hex.R);
	}

	/// <summary>
	/// Adds the specified HexCoords together, such that the result is the second
	/// defined relative to the first (or vice-versa).
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static HHex operator +(in HHex left, in HHex right)
	{
		return new HHex(left.Q + right.Q, left.R + right.R);
	}

	/// <summary>
	/// Subtracts the second HHex from the first.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static HHex operator -(in HHex left, in HHex right)
	{
		return new HHex(left.Q - right.Q, left.R - right.R);
	}

	/// <summary>
	/// Multiplies the specified HHex by the specified factor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static HHex operator *(in HHex hc, int factor)
	{
		return new HHex(hc.Q * factor, hc.R * factor);
	}

	/// <summary>
	/// Multiplies the specified HHex by the specified factor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static HHex operator *(int factor, in HHex hc)
	{
		return new HHex(hc.Q * factor, hc.R * factor);
	}

	/// <summary>
	/// Implicitly converts a VHex to an HHex.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator HHex(in VHex hex)
	{
		return new HHex(hex.Q, hex.R);
	}

	/// <summary>
	/// Implicitly converts an HHex to a 2-tuple.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator (int Q, int R)(in HHex hex)
	{
		return (Q: hex.Q, R: hex.R);
	}

	/// <summary>
	/// Implicitly converts a 2-tuple to an HHex.
	/// </summary>
	/// <param name="tuple"></param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator HHex(in (int Q, int R) tuple)
	{
		return new HHex(tuple.Q, tuple.R);
	}

	/// <summary>
	/// Implicitly converts an HHex to a 3-tuple.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator (int CubeX, int CubeY, int CubeZ)(in HHex hex)
	{
		return (CubeX: hex.CubeX, CubeY: hex.CubeY, CubeZ: hex.CubeZ);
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
				gui.Label("Q:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
				gui.Int32EditField(ref Q);
			}
			using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
			{
				gui.Label("R:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
				gui.Int32EditField(ref R);
			}
		}
		return this;
	}
}
