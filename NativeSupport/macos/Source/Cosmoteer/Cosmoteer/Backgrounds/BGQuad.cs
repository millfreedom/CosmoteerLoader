using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Backgrounds;

/// <summary>
/// The quad used to render background objects.
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
[CustomPrimitive(UnderlyingPrimitiveType.Triangles, 2, typeof(BGVert), new ushort[] { 0, 1, 2, 1, 3, 2 })]
internal struct BGQuad
{
	/// <summary>
	/// A vertex for a BGQuad.
	/// </summary>
	[StructLayout(LayoutKind.Sequential, Pack = 4)]
	public struct BGVert
	{
		[VertexField(Semantic.Position, 0)]
		public Vector3 Location;

		[VertexField(Semantic.Position, 1)]
		public Vector3 Center;

		[VertexField(Semantic.Color, 0)]
		public Color Color;

		[VertexField(Semantic.TextureCoordinate, 0)]
		public Vector2 TextureUV;

		[VertexField(Semantic.Tangent, 0)]
		public float RotSpeed;

		[VertexField(Semantic.Normal, 0)]
		public float TwinkleInterval;

		[VertexField(Semantic.Normal, 1)]
		public float TwinkleOffset;

		[VertexField(Semantic.Normal, 2)]
		public Color TwinkleAddColor;
	}

	[Serialize]
	[PortableHash]
	public BGVert V1;

	[Serialize]
	[PortableHash]
	public BGVert V2;

	[Serialize]
	[PortableHash]
	public BGVert V3;

	[Serialize]
	[PortableHash]
	public BGVert V4;

	/// <summary>
	/// Sets the position of this BGQuad to the specified Rect.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void SetPosition(Rect rect)
	{
		float rectLeft = rect.Left;
		float rectTop = rect.Top;
		float rectRight = rect.Right;
		float rectBottom = rect.Bottom;
		Vector2 center = rect.Center;
		V1.Location.X = rectLeft;
		V1.Location.Y = rectTop;
		V2.Location.X = rectRight;
		V2.Location.Y = rectTop;
		V3.Location.X = rectLeft;
		V3.Location.Y = rectBottom;
		V4.Location.X = rectRight;
		V4.Location.Y = rectBottom;
		V1.Center = center;
		V2.Center = center;
		V3.Center = center;
		V4.Center = center;
	}

	/// <summary>
	/// Sets the position of this BGQuad to the specified Rect of the specified rotation.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void SetPosition(Rect rect, float rot)
	{
		SetPosition(rect);
		RotateAround(rect.Center, rot);
	}

	/// <summary>
	/// Rotates the current position of this BGQuad by the specified radians around the specified point.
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
	/// Sets the twinkle parameters.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void SetTwinkle(float interval, float offset, Color addColor)
	{
		V1.TwinkleInterval = interval;
		V1.TwinkleOffset = offset;
		V1.TwinkleAddColor = addColor;
		V2.TwinkleInterval = interval;
		V2.TwinkleOffset = offset;
		V2.TwinkleAddColor = addColor;
		V3.TwinkleInterval = interval;
		V3.TwinkleOffset = offset;
		V3.TwinkleAddColor = addColor;
		V4.TwinkleInterval = interval;
		V4.TwinkleOffset = offset;
		V4.TwinkleAddColor = addColor;
	}

	/// <summary>
	/// Sets the rotation speed in radians per second.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void SetRotSpeed(float rotSpeed)
	{
		V1.RotSpeed = rotSpeed;
		V2.RotSpeed = rotSpeed;
		V3.RotSpeed = rotSpeed;
		V4.RotSpeed = rotSpeed;
	}
}
