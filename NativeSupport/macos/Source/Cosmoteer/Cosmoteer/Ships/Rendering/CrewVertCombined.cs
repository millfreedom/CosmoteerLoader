using System.Runtime.InteropServices;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Ships.Rendering;

/// <summary>
/// Stores vertex information for crew sprites, combining dynamic and static data.
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
internal struct CrewVertCombined(in CrewVertDynamic dynamicVert, in CrewVertStatic staticVert)
{
	[VertexField(Semantic.Position, 1)]
	public Vector3 Center = dynamicVert.Center;

	[VertexField(Semantic.Position, 2)]
	public Vector3 FromOffset = dynamicVert.FromOffset;

	[VertexField(Semantic.Position, 3)]
	public float CrewTime = dynamicVert.CrewTime;

	[VertexField(Semantic.Normal, 0)]
	public Vector3 LightNormal = dynamicVert.LightNormal;

	[VertexField(Semantic.Position, 0)]
	public Vector2 VertexOffset = staticVert.VertexOffset;

	[VertexField(Semantic.Tangent, 0)]
	public Vector4 Tangent = staticVert.Tangent;

	[VertexField(Semantic.Color, 0)]
	public Color ShirtColor = staticVert.ShirtColor;

	[VertexField(Semantic.Color, 1)]
	public Color SkinColor = staticVert.SkinColor;

	[VertexField(Semantic.Color, 2)]
	public Color HairColor = staticVert.HairColor;

	[VertexField(Semantic.TextureCoordinate, 0)]
	public Vector2 AnimTextureUV = staticVert.AnimTextureUV;

	[VertexField(Semantic.TextureCoordinate, 1)]
	public Vector2 AnimOffsetPerFrame = staticVert.AnimOffsetPerFrame;

	[VertexField(Semantic.TextureCoordinate, 2)]
	public float AnimInterval = staticVert.AnimInterval;

	[VertexField(Semantic.TextureCoordinate, 3)]
	public float AnimStartTime = staticVert.AnimStartTime;

	[VertexField(Semantic.TextureCoordinate, 4)]
	public Vector2 AnimFrames = staticVert.AnimFrames;

	[VertexField(Semantic.TextureCoordinate, 5)]
	public float AnimClamp = staticVert.AnimClamp;
}
