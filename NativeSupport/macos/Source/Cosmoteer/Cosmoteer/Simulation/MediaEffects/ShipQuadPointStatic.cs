using System.Runtime.InteropServices;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Simulation.MediaEffects;

[StructLayout(LayoutKind.Sequential, Pack = 4)]
[CustomPrimitive(UnderlyingPrimitiveType.Points, 1, typeof(ShipQuadPointStatic), new ushort[] { 0 })]
public struct ShipQuadPointStatic
{
	[VertexField(Semantic.Position, 0)]
	public Vector2 Location;

	[VertexField(Semantic.Position, 1)]
	public Vector2 Size;

	[VertexField(Semantic.TextureCoordinate, 0)]
	public Vector2 UVLocation;

	[VertexField(Semantic.TextureCoordinate, 1)]
	public Vector2 UVSize;
}
