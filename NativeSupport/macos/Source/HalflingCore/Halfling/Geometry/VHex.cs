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
/// Stores the coordinates of a particular flat-topped hex on a "vertical" hex grid using an "axial" coordinate system.
/// A 3rd implicit Z coordinate is automatically computed for use in algorithms that require a "cube" coordinate system.
/// </summary>
/// <remarks>
/// The coordinate system used and most of the hex algorithms in this class are taken from http://www.redblobgames.com/grids/hexagons/
/// </remarks>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
public struct VHex : IEquatable<VHex>, IComparable, IComparable<VHex>, IEditable, IFormattable, IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IBinarySerializable, IBaseSerializable<BinarySerializer, BinaryWriter>, IObjectBitsSerializable, IBaseSerializable<ObjectBitsSerializer, OBNode>, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>, IBinaryContentDeserializable, IBaseContentDeserializable<BinarySerializer, BinaryReader>, IObjectBitsContentDeserializable, IBaseContentDeserializable<ObjectBitsSerializer, OBNode>
{
	public static VHex Zero = default;

	public static VHex SE = new VHex(1, 0);

	public static VHex S = new VHex(0, 1);

	public static VHex SW = new VHex(-1, 1);

	public static VHex NW = new VHex(-1, 0);

	public static VHex N = new VHex(0, -1);

	public static VHex NE = new VHex(1, -1);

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
	/// Initializes a new VHex to the specified values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public VHex(int q, int r)
	{
		Q = q;
		R = r;
	}

	/// <summary>
	/// Deconstructs this VHex into its constituent Q and R "axial" coordinate values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly void Deconstruct(out int q, out int r)
	{
		q = Q;
		r = R;
	}

	/// <summary>
	/// Deconstructs this VHex into its constituent CubeX, CubeY, and CubeZ "cube" coordinate values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly void Deconstruct(out int cubeX, out int cubeY, out int cubeZ)
	{
		cubeX = CubeX;
		cubeY = CubeY;
		cubeZ = CubeZ;
	}

	/// <summary>
	/// Returns whether this VHex is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is VHex vhex)
		{
			return Equals(in vhex);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this VHex is equal to the specified VHex.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Equals(in VHex hc)
	{
		if (Q.Equals(hc.Q))
		{
			return R.Equals(hc.R);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this VHex is equal to the specified VHex.
	/// </summary>
	bool IEquatable<VHex>.Equals(VHex other)
	{
		return Equals(in other);
	}

	/// <summary>
	/// Returns the hash code for this particular VHex.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override readonly int GetHashCode()
	{
		return HashCode.Combine(Q, R);
	}

	/// <summary>
	/// Compares this VHex to the specified object.
	/// </summary>
	readonly int IComparable.CompareTo(object? obj)
	{
		return CompareTo((VHex)obj);
	}

	/// <summary>
	/// Compares this VHex to the specified VHex.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly int CompareTo(in VHex hc)
	{
		int result = Q.CompareTo(hc.Q);
		if (result != 0)
		{
			return result;
		}
		return R.CompareTo(hc.R);
	}

	/// <summary>
	/// Compares this VHex to the specified VHex.
	/// </summary>
	int IComparable<VHex>.CompareTo(VHex other)
	{
		return CompareTo(in other);
	}

	/// <summary>
	/// Returns a string description of this VHex using "axial" coordinates.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override readonly string ToString()
	{
		return $"({Q},{R})";
	}

	/// <summary>
	/// Returns the string representation of this VHex using the specified formatting.
	/// </summary>
	public readonly string ToString(string format)
	{
		return $"({Q.ToString(format)}, {R.ToString(format)})";
	}

	/// <summary>
	/// Returns the string representation of this VHex.
	/// </summary>
	public readonly string ToString(IFormatProvider provider)
	{
		return $"({Q.ToString(provider)}, {R.ToString(provider)})";
	}

	/// <summary>
	/// Returns the string representation of this VHex using the specified formatting.
	/// </summary>
	public readonly string ToString(string? format, IFormatProvider? provider)
	{
		return $"({Q.ToString(format, provider)}, {R.ToString(format, provider)})";
	}

	/// <summary>
	/// Returns the number of steps between this VHex and the specified VHex.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly int DistanceTo(in VHex hc)
	{
		int dx = CubeX - hc.CubeX;
		int dy = CubeY - hc.CubeY;
		int dz = CubeZ - hc.CubeZ;
		return (Mathx.Abs(dx) + Mathx.Abs(dy) + Mathx.Abs(dz)) / 2;
	}

	/// <summary>
	/// Returns whether this VHex is directly adjacent to the specified VHex.
	/// Returns false if they are the exact same coordinate or they are more than one unit distant.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool IsNeighborOf(in VHex hc)
	{
		return DistanceTo(in hc) == 1;
	}

	/// <summary>
	/// Returns all of the neighbors that lie in the specified directions.
	/// </summary>
	public readonly IEnumerable<VHex> GetNeighbors(VHexDirection neighbors = VHexDirection.All)
	{
		if ((neighbors & VHexDirection.SE) != 0)
		{
			yield return GetAtDirection(VHexDirection.SE);
		}
		if ((neighbors & VHexDirection.S) != 0)
		{
			yield return GetAtDirection(VHexDirection.S);
		}
		if ((neighbors & VHexDirection.SW) != 0)
		{
			yield return GetAtDirection(VHexDirection.SW);
		}
		if ((neighbors & VHexDirection.NW) != 0)
		{
			yield return GetAtDirection(VHexDirection.NW);
		}
		if ((neighbors & VHexDirection.N) != 0)
		{
			yield return GetAtDirection(VHexDirection.N);
		}
		if ((neighbors & VHexDirection.NE) != 0)
		{
			yield return GetAtDirection(VHexDirection.NE);
		}
	}

	/// <summary>
	/// Returns all of the hexes that are at least 'min' steps away and at most 'max'
	/// steps away from this VHex.
	/// </summary>
	public readonly IEnumerable<VHex> GetInRange(int min, int max)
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
						yield return new VHex(Q + dx, R + dz);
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
				yield return new VHex(Q + dx, R + dz2);
			}
		}
	}

	/// <summary>
	/// Returns all of the hexes that are at most 'max' steps away from this VHex.
	/// </summary>
	public readonly IEnumerable<VHex> GetInRange(int max)
	{
		for (int dx = -max; dx <= max; dx++)
		{
			for (int dy = Mathx.Max(-max, -dx - max); dy <= Mathx.Min(max, -dx + max); dy++)
			{
				int dz = -dx - dy;
				yield return new VHex(Q + dx, R + dz);
			}
		}
	}

	/// <summary>
	/// Returns the VHex that lies one step in the specified direction.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly VHex GetAtDirection(VHexDirection dir)
	{
		return dir switch
		{
			VHexDirection.SE => this + SE, 
			VHexDirection.S => this + S, 
			VHexDirection.SW => this + SW, 
			VHexDirection.NW => this + NW, 
			VHexDirection.N => this + N, 
			VHexDirection.NE => this + NE, 
			_ => throw new ArgumentException("The specified direction '" + dir.ToString() + "' is not valid."), 
		};
	}

	/// <summary>
	/// Returns the hexes creating the straightest path from this VHex
	/// to the specified VHex.
	/// </summary>
	/// <param name="includeStart">If true, this hex will be the first returned.</param>
	/// <param name="includeEnd">If true, the specified hex will be the last returned.</param>
	public readonly IEnumerable<VHex> GetStraightPathTo(VHex hex, bool includeStart = false, bool includeEnd = true)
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
	/// Returns the result of rotating this VHex by the specified number of 60-degree clockwise rotations.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly VHex Rotate(int rotations)
	{
		rotations = Mathx.Wrap(rotations, 0, 5);
		return rotations switch
		{
			0 => this, 
			1 => new VHex(-CubeZ, -CubeY), 
			2 => new VHex(CubeY, CubeX), 
			3 => new VHex(-CubeX, -CubeZ), 
			4 => new VHex(CubeZ, CubeY), 
			5 => new VHex(-CubeY, -CubeX), 
			_ => throw new Exception("Internal error."), 
		};
	}

	/// <summary>
	/// Returns the result of rotating this VHex around the specified VHex by the specified number of 60-degree clockwise rotations.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly VHex RotateAround(in VHex hex, int rotations)
	{
		return (this - hex).Rotate(rotations) + hex;
	}

	/// <summary>
	/// Returns "offset" style coordinates equivalent to this VHex.
	/// </summary>
	/// <param name="offsetType">Whether even or odd rows are offset, or null to use VHex.DefaultOffsetType.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly IntVector2 ToOffset(HexOffsetType? offsetType = null)
	{
		HexOffsetType t = offsetType ?? DefaultOffsetType;
		return t switch
		{
			HexOffsetType.Odd => new IntVector2(CubeX, CubeZ + (CubeX - (CubeX & 1)) / 2), 
			HexOffsetType.Even => new IntVector2(CubeX, CubeZ + (CubeX + (CubeX & 1)) / 2), 
			_ => throw new ArgumentOutOfRangeException("offsetType", t, null), 
		};
	}

	/// <summary>
	/// Returns the floating-point location of this VHex assuming that the (0,0,0)
	/// hex is centered on point (0,0) and that the diameter (corner-to-corner)
	/// of a hex is 1.0.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Vector2 ToPoint()
	{
		return new Vector2(0.75f * (float)Q, 0.8660254f * ((float)R + (float)Q / 2f));
	}

	/// <summary>
	/// Returns the floating-point locations of the six corners of this VHex.
	/// Assumes that the (0,0,0) hex is centered on point (0,0) and that the diameter
	/// (corner-to-corner) of a hex is 1.0.
	/// </summary>
	public readonly IEnumerable<Vector2> GetCorners()
	{
		Vector2 center = ToPoint();
		for (int i = 0; i < 6; i++)
		{
			float a = (float)i * ((float)Math.PI * 2f) / 6f;
			yield return center + Vector2.FromAngle(a) / 2f;
		}
	}

	/// <summary>
	/// Returns the floating-point edge segments of the six sides of this VHex.
	/// Assumes that the (0,0,0) hex is centered on point (0,0) and that the diameter
	/// (corner-to-corner) of a hex is 1.0.
	/// </summary>
	public readonly IEnumerable<Segment> GetEdges()
	{
		Vector2 center = ToPoint();
		Vector2 p1 = center + Vector2.FromAngle(5.235988f) / 2f;
		for (int i = 0; i < 6; i++)
		{
			float a2 = (float)i * ((float)Math.PI * 2f) / 6f;
			Vector2 p2 = center + Vector2.FromAngle(a2) / 2f;
			yield return new Segment(in p1, in p2);
			p1 = p2;
		}
	}

	/// <summary>
	/// Returns the floating-point edge segment of this HHex at that specified direction.
	/// </summary>
	public readonly Segment GetEdge(VHexDirection dir)
	{
		int i = dir switch
		{
			VHexDirection.SE => 0, 
			VHexDirection.S => 1, 
			VHexDirection.SW => 2, 
			VHexDirection.NW => 3, 
			VHexDirection.N => 4, 
			VHexDirection.NE => 5, 
			_ => throw new ArgumentOutOfRangeException("dir", dir, null), 
		};
		Vector2 center = ToPoint();
		float a1 = (float)i * ((float)Math.PI * 2f) / 6f;
		float a2 = (float)((i + 1) % 6) * ((float)Math.PI * 2f) / 6f;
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
	/// Returns an VHex that is equivalent to the specified "offset" style coordinates.
	/// </summary>
	/// <param name="offsetType">Whether even or odd rows are offset, or null to use VHex.DefaultOffsetType.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static VHex FromOffset(in IntVector2 offsetCoord, HexOffsetType? offsetType = null)
	{
		HexOffsetType t = offsetType ?? DefaultOffsetType;
		return t switch
		{
			HexOffsetType.Odd => new VHex(offsetCoord.X, offsetCoord.Y - (offsetCoord.X - (offsetCoord.X & 1)) / 2), 
			HexOffsetType.Even => new VHex(offsetCoord.X, offsetCoord.Y - (offsetCoord.X + (offsetCoord.X & 1)) / 2), 
			_ => throw new ArgumentOutOfRangeException("offsetType", t, null), 
		};
	}

	/// <summary>
	/// Returns the VHex that contains the specified floating-point location assuming that the (0,0,0)
	/// hex is centered on point (0,0) and that the diameter (corner-to-corner) of a hex is 1.0.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static VHex FromPoint(in Vector2 point)
	{
		float q = point.X * 1.3333334f;
		float r = (point.Y * 0.57735026f - point.X / 3f) * 2f;
		return RoundFromFloats(q, r);
	}

	/// <summary>
	/// Rounds a hex defined by the specified floating-point axial coordinates to the nearest integer VHex.
	/// </summary>
	public static VHex RoundFromFloats(float q, float r)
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
		return new VHex((int)rx, (int)rz);
	}

	/// <summary>
	/// Returns whether this VHex is equal to the specified VHex.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator ==(in VHex left, in VHex right)
	{
		if (left.Q == right.Q)
		{
			return left.R == right.R;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this VHex is not equal to the specified VHex.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator !=(in VHex left, in VHex right)
	{
		if (left.Q == right.Q)
		{
			return left.R != right.R;
		}
		return true;
	}

	/// <summary>
	/// Flips the specified VHex around the origin.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static VHex operator -(in VHex hex)
	{
		return new VHex(-hex.Q, -hex.R);
	}

	/// <summary>
	/// Adds the specified HexCoords together, such that the result is the second
	/// defined relative to the first (or vice-versa).
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static VHex operator +(in VHex left, in VHex right)
	{
		return new VHex(left.Q + right.Q, left.R + right.R);
	}

	/// <summary>
	/// Subtracts the second VHex from the first.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static VHex operator -(in VHex left, in VHex right)
	{
		return new VHex(left.Q - right.Q, left.R - right.R);
	}

	/// <summary>
	/// Multiplies the specified VHex by the specified factor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static VHex operator *(in VHex hc, int factor)
	{
		return new VHex(hc.Q * factor, hc.R * factor);
	}

	/// <summary>
	/// Multiplies the specified VHex by the specified factor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static VHex operator *(int factor, in VHex hc)
	{
		return new VHex(hc.Q * factor, hc.R * factor);
	}

	/// <summary>
	/// Implicitly converts an HHex to a VHex.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator VHex(in HHex hex)
	{
		return new VHex(hex.Q, hex.R);
	}

	/// <summary>
	/// Implicitly converts an VHex to a 2-tuple.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator (int Q, int R)(in VHex hex)
	{
		return (Q: hex.Q, R: hex.R);
	}

	/// <summary>
	/// Implicitly converts a 2-tuple to an VHex.
	/// </summary>
	/// <param name="tuple"></param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator VHex(in (int Q, int R) tuple)
	{
		return new VHex(tuple.Q, tuple.R);
	}

	/// <summary>
	/// Implicitly converts an VHex to a 3-tuple.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator (int CubeX, int CubeY, int CubeZ)(in VHex hex)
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
