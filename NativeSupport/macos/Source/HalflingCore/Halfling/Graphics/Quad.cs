using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Halfling.Graphics;

/// <summary>
/// A renderable quadrangle composed of four Vert (vertex) structs.
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[CustomPrimitive(UnderlyingPrimitiveType.Triangles, 2, typeof(Vert), new ushort[] { 0, 1, 2, 1, 3, 2 })]
public struct Quad : IEquatable<Quad>
{
	public static readonly Rect DefaultUVRect = new Rect(0f, 0f, 1f, 1f);

	[Serialize(InheritMember = true)]
	[PortableHash]
	public Vert V1;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public Vert V2;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public Vert V3;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public Vert V4;

	/// <summary>
	/// Initializes a new Quad from the specified Verts.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Quad(Vert v1, Vert v2, Vert v3, Vert v4)
	{
		V1 = v1;
		V2 = v2;
		V3 = v3;
		V4 = v4;
	}

	/// <summary>
	/// Initializes a new Quad from the specified location and sprite object.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Quad(Vector2 location, ISprite sprite)
		: this(new Rect(in location, sprite.Size), sprite.VertexColor, sprite.UVRect)
	{
	}

	/// <summary>
	/// Initializes a new Quad from the specified rect and sprite object.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Quad(Rect rect, ISprite sprite)
		: this(rect, sprite.VertexColor, sprite.UVRect)
	{
	}

	/// <summary>
	/// Initializes a new Quad from the specified location, rotation, and sprite object.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Quad(Vector2 location, float rot, ISprite sprite)
		: this(new Rect(in location, sprite.Size).RotateAroundCenter(rot), sprite.VertexColor, sprite.UVRect)
	{
	}

	/// <summary>
	/// Initializes a new Quad from the specified rect, rotation, and sprite object.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Quad(Rect rect, float rot, ISprite sprite)
		: this(rect.RotateAroundCenter(rot), sprite.VertexColor, sprite.UVRect)
	{
	}

	/// <summary>
	/// Initializes a new Quad from the specified rect, rotation, and sprite object.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Quad(RotRect rect, ISprite sprite)
		: this(rect, sprite.VertexColor, sprite.UVRect)
	{
	}

	/// <summary>
	/// Initializes a new Quad from the specified information.
	/// </summary>
	/// <param name="rect">Rectangle location of the quad.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Quad(Rect rect)
		: this(rect, Color.White, DefaultUVRect)
	{
	}

	/// <summary>
	/// Initializes a new Quad from the specified information.
	/// </summary>
	/// <param name="rect">Rectangle location of the quad.</param>
	/// <param name="color">Color of the quad.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Quad(Rect rect, Color color)
		: this(rect, color, DefaultUVRect)
	{
	}

	/// <summary>
	/// Initializes a new Quad from the specified information.
	/// </summary>
	/// <param name="rect">Rectangle location of the quad.</param>
	/// <param name="uvRect">Source rectangle on the Texture.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Quad(Rect rect, Rect uvRect)
		: this(rect, Color.White, uvRect)
	{
	}

	/// <summary>
	/// Initializes a new Quad from the specified information.
	/// </summary>
	/// <param name="rect">Rectangle location of the quad.</param>
	/// <param name="color">Color of the quad.</param>
	/// <param name="uvRect">Source rectangle on the Texture.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Quad(Rect rect, Color color, Rect uvRect)
	{
		V1.Location = new Vector3(rect.Left, rect.Top, 0f);
		V1.Color = color;
		V1.TextureUV = new Vector2(uvRect.Left, uvRect.Top);
		V2.Location = new Vector3(rect.Right, rect.Top, 0f);
		V2.Color = color;
		V2.TextureUV = new Vector2(uvRect.Right, uvRect.Top);
		V3.Location = new Vector3(rect.Left, rect.Bottom, 0f);
		V3.Color = color;
		V3.TextureUV = new Vector2(uvRect.Left, uvRect.Bottom);
		V4.Location = new Vector3(rect.Right, rect.Bottom, 0f);
		V4.Color = color;
		V4.TextureUV = new Vector2(uvRect.Right, uvRect.Bottom);
	}

	/// <summary>
	/// Initializes a new Quad from the specified information.
	/// </summary>
	/// <param name="rect">Rectangle location of the quad.</param>
	/// <param name="color">Color of the quad.</param>
	/// <param name="uvRect">Source rectangle on the Texture.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Quad(RotRect rect, Color color, Rect uvRect)
	{
		rect.GetCorners(out var corner1, out var corner2, out var corner3, out var corner4);
		V1.Location = corner1;
		V1.Color = color;
		V1.TextureUV = new Vector2(uvRect.Left, uvRect.Top);
		V2.Location = corner2;
		V2.Color = color;
		V2.TextureUV = new Vector2(uvRect.Right, uvRect.Top);
		V3.Location = corner3;
		V3.Color = color;
		V3.TextureUV = new Vector2(uvRect.Left, uvRect.Bottom);
		V4.Location = corner4;
		V4.Color = color;
		V4.TextureUV = new Vector2(uvRect.Right, uvRect.Bottom);
	}

	/// <summary>
	/// Initializes a new Quad from the specified information.
	/// </summary>
	/// <param name="rect">Rectangle location of the quad.</param>
	/// <param name="rot">Rotation of the quad around the center of the rect.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Quad(Rect rect, float rot)
		: this(rect.RotateAroundCenter(rot), Color.White, DefaultUVRect)
	{
	}

	/// <summary>
	/// Initializes a new Quad from the specified information.
	/// </summary>
	/// <param name="rect">Rectangle location of the quad.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Quad(RotRect rect)
		: this(rect, Color.White, DefaultUVRect)
	{
	}

	/// <summary>
	/// Initializes a new Quad from the specified information.
	/// </summary>
	/// <param name="rect">Rectangle location of the quad.</param>
	/// <param name="rot">Rotation of the quad around the center of the rect.</param>
	/// <param name="color">Color of the quad.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Quad(Rect rect, float rot, Color color)
		: this(rect.RotateAroundCenter(rot), color, DefaultUVRect)
	{
	}

	/// <summary>
	/// Initializes a new Quad from the specified information.
	/// </summary>
	/// <param name="rect">Rectangle location of the quad.</param>
	/// <param name="color">Color of the quad.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Quad(RotRect rect, Color color)
		: this(rect, color, DefaultUVRect)
	{
	}

	/// <summary>
	/// Initializes a new Quad from the specified information.
	/// </summary>
	/// <param name="rect">Rectangle location of the quad.</param>
	/// <param name="rot">Rotation of the quad around the center of the rect.</param>
	/// <param name="uvRect">Source rectangle on the Texture.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Quad(Rect rect, float rot, Rect uvRect)
		: this(rect.RotateAroundCenter(rot), Color.White, uvRect)
	{
	}

	/// <summary>
	/// Initializes a new Quad from the specified information.
	/// </summary>
	/// <param name="rect">Rectangle location of the quad.</param>
	/// <param name="uvRect">Source rectangle on the Texture.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Quad(RotRect rect, Rect uvRect)
		: this(rect, Color.White, uvRect)
	{
	}

	/// <summary>
	/// Initializes a new Quad from the specified information.
	/// </summary>
	/// <param name="rect">Rectangle location of the quad.</param>
	/// <param name="rot">Rotation of the quad around the center of the rect.</param>
	/// <param name="color">Color of the quad.</param>
	/// <param name="uvRect">Source rectangle on the Texture.</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Quad(Rect rect, float rot, Color color, Rect uvRect)
		: this(rect.RotateAroundCenter(rot), color, uvRect)
	{
	}

	/// <summary>
	/// Deconstructs this Quad into its constituent vertexes.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly void Deconstruct(out Vert v1, out Vert v2, out Vert v3, out Vert v4)
	{
		v1 = V1;
		v2 = V2;
		v3 = V3;
		v4 = V4;
	}

	/// <summary>
	/// Sets the position of this Quad to the specified Rect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void SetPosition(Rect rect)
	{
		float rectLeft = rect.Left;
		float rectTop = rect.Top;
		float rectRight = rect.Right;
		float rectBottom = rect.Bottom;
		V1.Location.X = rectLeft;
		V1.Location.Y = rectTop;
		V2.Location.X = rectRight;
		V2.Location.Y = rectTop;
		V3.Location.X = rectLeft;
		V3.Location.Y = rectBottom;
		V4.Location.X = rectRight;
		V4.Location.Y = rectBottom;
	}

	/// <summary>
	/// Sets the position of this Quad to the specified Rect of the specified rotation.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void SetPosition(Rect rect, float rot)
	{
		SetPosition(rect);
		RotateAround(rect.Center, rot);
	}

	/// <summary>
	/// Offsets this Quad's vertexes by the specified offset.
	/// </summary>
	public void OffsetPosition(Vector3 offset)
	{
		V1.Location += offset;
		V2.Location += offset;
		V3.Location += offset;
		V4.Location += offset;
	}

	/// <summary>
	/// Rotates the current position of this Quad by the specified radians around the specified point.
	/// </summary>
	public void RotateAround(Vector2 point, float radians)
	{
		Mathx.SinCos(radians, out var sinRot, out var cosRot);
		Vector2 p1CenterDiff = (Vector2)V1.Location - point;
		Vector2 p2CenterDiff = (Vector2)V2.Location - point;
		Vector2 p3CenterDiff = (Vector2)V3.Location - point;
		Vector2 p4CenterDiff = (Vector2)V4.Location - point;
		V1.Location = new Vector3(p1CenterDiff.X * cosRot - p1CenterDiff.Y * sinRot + point.X, p1CenterDiff.X * sinRot + p1CenterDiff.Y * cosRot + point.Y, V1.Location.Z);
		V2.Location = new Vector3(p2CenterDiff.X * cosRot - p2CenterDiff.Y * sinRot + point.X, p2CenterDiff.X * sinRot + p2CenterDiff.Y * cosRot + point.Y, V2.Location.Z);
		V3.Location = new Vector3(p3CenterDiff.X * cosRot - p3CenterDiff.Y * sinRot + point.X, p3CenterDiff.X * sinRot + p3CenterDiff.Y * cosRot + point.Y, V3.Location.Z);
		V4.Location = new Vector3(p4CenterDiff.X * cosRot - p4CenterDiff.Y * sinRot + point.X, p4CenterDiff.X * sinRot + p4CenterDiff.Y * cosRot + point.Y, V4.Location.Z);
	}

	/// <summary>
	/// Translates the two left vertices by the specified vector.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void SlideLeftEdge(Vector2 v)
	{
		V1.Location += (Vector3)v;
		V3.Location += (Vector3)v;
	}

	/// <summary>
	/// Translates the two right vertices by the specified vector.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void SlideRightEdge(Vector2 v)
	{
		V2.Location += (Vector3)v;
		V4.Location += (Vector3)v;
	}

	/// <summary>
	/// Translates the two top vertices by the specified vector.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void SlideTopEdge(Vector2 v)
	{
		V1.Location += (Vector3)v;
		V2.Location += (Vector3)v;
	}

	/// <summary>
	/// Translates the two bottom vertices by the specified vector.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void SlideBottomEdge(Vector2 v)
	{
		V3.Location += (Vector3)v;
		V4.Location += (Vector3)v;
	}

	/// <summary>
	/// Sets the z depth of each vertex to the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void SetZ(float z)
	{
		V1.Location.Z = z;
		V2.Location.Z = z;
		V3.Location.Z = z;
		V4.Location.Z = z;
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
		V4.Color = color;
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
		V4.Color *= colorFactor;
	}

	/// <summary>
	/// Sets both texture UV coordinate sets to the specified Rect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void SetUVs(Rect uvRect)
	{
		float uvRectLeft = uvRect.Left;
		float uvRectTop = uvRect.Top;
		float uvRectRight = uvRect.Right;
		float uvRectBottom = uvRect.Bottom;
		V1.TextureUV.X = uvRectLeft;
		V1.TextureUV.Y = uvRectTop;
		V2.TextureUV.X = uvRectRight;
		V2.TextureUV.Y = uvRectTop;
		V3.TextureUV.X = uvRectLeft;
		V3.TextureUV.Y = uvRectBottom;
		V4.TextureUV.X = uvRectRight;
		V4.TextureUV.Y = uvRectBottom;
	}

	/// <summary>
	/// Returns whether this Quad is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (obj is Quad q)
		{
			return Equals(q);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Quad is equal to the specified Quad.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Equals(Quad quad)
	{
		if (V1.Equals(quad.V1) && V2.Equals(quad.V2) && V3.Equals(quad.V3))
		{
			return V4.Equals(quad.V4);
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this Quad.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override readonly int GetHashCode()
	{
		int hash = 17;
		hash = hash * 23 + V1.GetHashCode();
		hash = hash * 23 + V2.GetHashCode();
		hash = hash * 23 + V3.GetHashCode();
		return hash * 23 + V4.GetHashCode();
	}

	/// <summary>
	/// Returns whether the specified Quads are equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator ==(Quad quad1, Quad quad2)
	{
		return quad1.Equals(quad2);
	}

	/// <summary>
	/// Returns whether the specified Quads are not equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator !=(Quad quad1, Quad quad2)
	{
		return !quad1.Equals(quad2);
	}
}
