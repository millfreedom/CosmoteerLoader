using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Halfling.Graphics;

/// <summary>
/// A renderable line segment composed of two Vert (vertex) structs.
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[CustomPrimitive(UnderlyingPrimitiveType.Lines, 1, typeof(Vert), new ushort[] { 0, 1 })]
public struct Seg : IEquatable<Seg>
{
	public static readonly Segment DefaultUVSegment = new Segment(new Vector2(0f, 0f), new Vector2(1f, 1f));

	[Serialize(InheritMember = true)]
	[PortableHash]
	public Vert V1;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public Vert V2;

	/// <summary>
	/// Initializes a new Seg from the specified Verts.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Seg(Vert v1, Vert v2)
	{
		V1 = v1;
		V2 = v2;
	}

	/// <summary>
	/// Initializes a new Seg from the specified information.
	/// </summary>
	/// <param name="seg">Line segment describing the position of the Seg.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Seg(Segment seg)
		: this(seg, Color.White, DefaultUVSegment)
	{
	}

	/// <summary>
	/// Initializes a new Seg from the specified points.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Seg(Vector2 point1, Vector2 point2)
		: this(point1, point2, Color.White, DefaultUVSegment)
	{
	}

	/// <summary>
	/// Initializes a new Seg from the specified information.
	/// </summary>
	/// <param name="seg">Line segment describing the position of the Seg.</param>
	/// <param name="color">Color of the Seg.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Seg(Segment seg, Color color)
		: this(seg, color, DefaultUVSegment)
	{
	}

	/// <summary>
	/// Initializes a new Seg from the specified information.
	/// </summary>
	/// <param name="color">Color of the Seg.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Seg(Vector2 point1, Vector2 point2, Color color)
		: this(point1, point2, color, DefaultUVSegment)
	{
	}

	/// <summary>
	/// Initializes a new Seg from the specified information.
	/// </summary>
	/// <param name="seg">Line segment describing the position of the Seg.</param>
	/// <param name="uvSeg">Source coordinates on the Texture.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Seg(Segment seg, Segment uvSeg)
		: this(seg, Color.White, uvSeg)
	{
	}

	/// <summary>
	/// Initializes a new Seg from the specified information.
	/// </summary>
	/// <param name="uvSeg">Source coordinates on the Texture.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Seg(Vector2 point1, Vector2 point2, Segment uvSeg)
		: this(point1, point2, Color.White, uvSeg)
	{
	}

	/// <summary>
	/// Initializes a new Seg from the specified information.
	/// </summary>
	/// <param name="seg">Line segment describing the position of the Seg.</param>
	/// <param name="color">Color of the Seg.</param>
	/// <param name="uvSeg">Source coordinates on the Texture.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Seg(Segment seg, Color color, Segment uvSeg)
		: this(seg.Point1, seg.Point2, color, uvSeg)
	{
	}

	/// <summary>
	/// Initializes a new Seg from the specified information.
	/// </summary>
	/// <param name="color">Color of the Seg.</param>
	/// <param name="uvSeg">Source coordinates on the Texture.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Seg(Vector2 point1, Vector2 point2, Color color, Segment uvSeg)
	{
		V1.Location = point1;
		V1.Color = color;
		V1.TextureUV = uvSeg.Point1;
		V2.Location = point2;
		V2.Color = color;
		V2.TextureUV = uvSeg.Point2;
	}

	/// <summary>
	/// Deconstructs this Seg into its constituent vertexes.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly void Deconstruct(out Vert v1, out Vert v2)
	{
		v1 = V1;
		v2 = V2;
	}

	/// <summary>
	/// Sets the position of this Seg to the specified Segment.
	/// </summary>
	public void SetPosition(Segment seg)
	{
		V1.Location.X = seg.Point1.X;
		V1.Location.Y = seg.Point1.Y;
		V2.Location.X = seg.Point2.X;
		V2.Location.Y = seg.Point2.Y;
	}

	/// <summary>
	/// Rotates the current position of this Seg by the specified radians around the specified point.
	/// </summary>
	public void RotateAround(float radians, Vector2 point)
	{
		Mathx.SinCos(radians, out var sinRot, out var cosRot);
		Vector2 p1CenterDiff = (Vector2)V1.Location - point;
		Vector2 p2CenterDiff = (Vector2)V2.Location - point;
		V1.Location = new Vector3(p1CenterDiff.X * cosRot - p1CenterDiff.Y * sinRot + point.X, p1CenterDiff.X * sinRot + p1CenterDiff.Y * cosRot + point.Y, V1.Location.Z);
		V2.Location = new Vector3(p2CenterDiff.X * cosRot - p2CenterDiff.Y * sinRot + point.X, p2CenterDiff.X * sinRot + p2CenterDiff.Y * cosRot + point.Y, V2.Location.Z);
	}

	/// <summary>
	/// Sets the z depth of each vertex to the specified value.
	/// </summary>
	public void SetZ(float z)
	{
		V1.Location.Z = z;
		V2.Location.Z = z;
	}

	/// <summary>
	/// Sets the color of each vertex to the specified value.
	/// </summary>
	public void SetColor(Color color)
	{
		V1.Color = color;
		V2.Color = color;
	}

	/// <summary>
	/// Multiplies the color of each vertex component-wise by the specified color.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void MultiplyColor(Color colorFactor)
	{
		V1.Color *= colorFactor;
		V2.Color *= colorFactor;
	}

	/// <summary>
	/// Sets both texture UV coordinate sets to the specified Segment.
	/// </summary>
	public void SetUVs(Segment uvSeg)
	{
		V1.TextureUV = uvSeg.Point1;
		V2.TextureUV = uvSeg.Point2;
	}

	/// <summary>
	/// Returns whether this Seg is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is Seg s)
		{
			return Equals(s);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Seg is equal to the specified Seg.
	/// </summary>
	public readonly bool Equals(Seg seg)
	{
		if (V1.Equals(seg.V1))
		{
			return V2.Equals(seg.V2);
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this Seg.
	/// </summary>
	public override readonly int GetHashCode()
	{
		int hash = 17;
		hash = hash * 23 + V1.GetHashCode();
		return hash * 23 + V2.GetHashCode();
	}

	/// <summary>
	/// Returns whether the specified Segs are equal.
	/// </summary>
	public static bool operator ==(Seg seg1, Seg seg2)
	{
		return seg1.Equals(seg2);
	}

	/// <summary>
	/// Returns whether the specified Segs are not equal.
	/// </summary>
	public static bool operator !=(Seg seg1, Seg seg2)
	{
		return !seg1.Equals(seg2);
	}
}
