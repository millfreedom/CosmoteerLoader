using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Halfling.Graphics;

/// <summary>
/// Stores position, color, and texture coordinate information about a particular vertex point.
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[CustomPrimitive(UnderlyingPrimitiveType.Points, 1, typeof(Vert), new ushort[] { 0 })]
public struct Vert : IEquatable<Vert>
{
	[Serialize(InheritMember = true)]
	[PortableHash]
	[VertexField(Semantic.Position, 0)]
	public Vector3 Location;

	[Serialize(InheritMember = true)]
	[PortableHash]
	[VertexField(Semantic.Color, 0)]
	public Color Color;

	[Serialize(InheritMember = true)]
	[PortableHash]
	[VertexField(Semantic.TextureCoordinate, 0)]
	public Vector2 TextureUV;

	/// <summary>
	/// Initializes a new Vert.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Vert(Vector3 location, Color color)
	{
		Location = location;
		Color = color;
		TextureUV = Vector2.Zero;
	}

	/// <summary>
	/// Initializes a new Vert.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Vert(Vector3 location, Color color, Vector2 textureUV)
	{
		Location = location;
		Color = color;
		TextureUV = textureUV;
	}

	/// <summary>
	/// Returns whether this Vert is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is Vert v)
		{
			return Equals(v);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Vert is equal to the specified Vert.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Equals(Vert vertex)
	{
		if (Location.Equals(in vertex.Location) && Color.Equals(in vertex.Color))
		{
			return TextureUV.Equals(in vertex.TextureUV);
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this Vert.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override readonly int GetHashCode()
	{
		int hash = 17;
		hash = hash * 23 + Location.GetHashCode();
		hash = hash * 23 + Color.GetHashCode();
		return hash * 23 + TextureUV.GetHashCode();
	}

	/// <summary>
	/// Returns whether the specified Verts are equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator ==(Vert v1, Vert v2)
	{
		return v1.Equals(v2);
	}

	/// <summary>
	/// Returns whether the specified Verts are not equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator !=(Vert v1, Vert v2)
	{
		return !v1.Equals(v2);
	}
}
