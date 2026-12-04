using System.Runtime.InteropServices;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Bullets.Graphics;

/// <summary>
/// Stores position, color, and texture coordinate information about a particular vertex point.
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
[CustomPrimitive(UnderlyingPrimitiveType.Points, 1, typeof(BulletVert), new ushort[] { 0 })]
public struct BulletVert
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
	public Vector4 Tangent;

	[VertexField(Semantic.Normal, 0)]
	public Vector3 LightNormal;
}
