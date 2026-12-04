using System.Runtime.InteropServices;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Ships.Rendering;

/// <summary>
/// Stores infrequently-changing vertex information for crew sprites.
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
internal struct CrewVertStatic
{
	[VertexField(Semantic.Position, 0)]
	public Vector2 VertexOffset;

	[VertexField(Semantic.Tangent, 0)]
	public Vector4 Tangent;

	[VertexField(Semantic.Color, 0)]
	public Color ShirtColor;

	[VertexField(Semantic.Color, 1)]
	public Color SkinColor;

	[VertexField(Semantic.Color, 2)]
	public Color HairColor;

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
}
