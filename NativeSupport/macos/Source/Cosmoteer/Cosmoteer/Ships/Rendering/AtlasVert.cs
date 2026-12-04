using System.Runtime.InteropServices;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Ships.Rendering;

/// <summary>
/// Stores position, color, texture coordinate, and animation information about a particular vertex point.
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
[CustomPrimitive(UnderlyingPrimitiveType.Points, 1, typeof(AtlasVert), new ushort[] { 0 })]
internal struct AtlasVert
{
	[VertexField(Semantic.Position, 0)]
	public Vector3 Location;

	[VertexField(Semantic.Position, 1)]
	public Vector3 Center;

	[VertexField(Semantic.Tangent, 0)]
	public Vector4 Tangent;

	[VertexField(Semantic.Color, 0)]
	public Color Color;

	[VertexField(Semantic.TextureCoordinate, 6)]
	public Vector2 SpriteUV;

	[VertexField(Semantic.TextureCoordinate, 0)]
	public Vector2 AnimTextureUV;

	[VertexField(Semantic.TextureCoordinate, 1)]
	public Vector2 AnimOffsetPerFrame;

	[VertexField(Semantic.TextureCoordinate, 2)]
	public float AnimInterval;

	[VertexField(Semantic.TextureCoordinate, 3)]
	public float AnimStartTime;

	[VertexField(Semantic.TextureCoordinate, 4)]
	public Vector2 AnimFrames;

	[VertexField(Semantic.TextureCoordinate, 5)]
	public float AnimClamp;

	[VertexField(Semantic.Position, 2)]
	public Vector3 RotateAround;

	[VertexField(Semantic.Position, 3)]
	public float RotSpeed;
}
