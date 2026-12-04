using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Halfling.Graphics;

/// <summary>
/// A renderable triangle composed of three Vert (vertex) structs.
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[CustomPrimitive(UnderlyingPrimitiveType.Triangles, 1, typeof(Vert), new ushort[] { 0, 1, 2 })]
public struct Tri : IEquatable<Tri>
{
	[Serialize(InheritMember = true)]
	[PortableHash]
	public Vert V1;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public Vert V2;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public Vert V3;

	/// <summary>
	/// Initializes a new Tri from the specified Verts.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Tri(Vert v1, Vert v2, Vert v3)
	{
		V1 = v1;
		V2 = v2;
		V3 = v3;
	}

	/// <summary>
	/// Initializes a new Tri from the specified points and color.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Tri(Vector2 p1, Vector2 p2, Vector2 p3, Color color)
	{
		V1 = new Vert(p1, color);
		V2 = new Vert(p2, color);
		V3 = new Vert(p3, color);
	}

	/// <summary>
	/// Deconstructs this Tri into its constituent vertexes.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly void Deconstruct(out Vert v1, out Vert v2, out Vert v3)
	{
		v1 = V1;
		v2 = V2;
		v3 = V3;
	}

	/// <summary>
	/// Rotates the current position of this Tri by the specified radians around the specified point.
	/// </summary>
	public void RotateAround(float radians, Vector2 point)
	{
		Mathx.SinCos(radians, out var sinRot, out var cosRot);
		Vector2 p1CenterDiff = (Vector2)V1.Location - point;
		Vector2 p2CenterDiff = (Vector2)V2.Location - point;
		Vector2 p3CenterDiff = (Vector2)V3.Location - point;
		V1.Location = new Vector3(p1CenterDiff.X * cosRot - p1CenterDiff.Y * sinRot + point.X, p1CenterDiff.X * sinRot + p1CenterDiff.Y * cosRot + point.Y, V1.Location.Z);
		V2.Location = new Vector3(p2CenterDiff.X * cosRot - p2CenterDiff.Y * sinRot + point.X, p2CenterDiff.X * sinRot + p2CenterDiff.Y * cosRot + point.Y, V2.Location.Z);
		V3.Location = new Vector3(p3CenterDiff.X * cosRot - p3CenterDiff.Y * sinRot + point.X, p3CenterDiff.X * sinRot + p3CenterDiff.Y * cosRot + point.Y, V3.Location.Z);
	}

	/// <summary>
	/// Sets the z depth of eah vertex to the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void SetZ(float z)
	{
		V1.Location.Z = z;
		V2.Location.Z = z;
		V3.Location.Z = z;
	}

	/// <summary>
	/// Sets the color of each vertex to the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void SetColor(Color color)
	{
		V1.Color = color;
		V2.Color = color;
		V3.Color = color;
	}

	/// <summary>
	/// Multiplies the color of each vertex component-wise by the specified color.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void MultiplyColor(Color colorFactor)
	{
		V1.Color *= colorFactor;
		V2.Color *= colorFactor;
		V3.Color *= colorFactor;
	}

	/// <summary>
	/// Returns whether this Tri is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is Tri t)
		{
			return Equals(t);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Tri is equal to the specified Tri.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Equals(Tri tri)
	{
		if (V1.Equals(tri.V1) && V2.Equals(tri.V2))
		{
			return V3.Equals(tri.V3);
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this Tri.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override readonly int GetHashCode()
	{
		int hash = 17;
		hash = hash * 23 + V1.GetHashCode();
		hash = hash * 23 + V2.GetHashCode();
		return hash * 23 + V3.GetHashCode();
	}

	/// <summary>
	/// Returns whether the specified Tris are equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator ==(Tri tri1, Tri tri2)
	{
		return tri1.Equals(tri2);
	}

	/// <summary>
	/// Returns whether the specified Tris are not equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator !=(Tri tri1, Tri tri2)
	{
		return !tri1.Equals(tri2);
	}
}
