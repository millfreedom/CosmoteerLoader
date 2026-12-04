using System.Runtime.InteropServices;
using Halfling.Graphics;

namespace Cosmoteer.Simulation.MediaEffects;

[StructLayout(LayoutKind.Sequential, Pack = 4)]
[CustomPrimitive(UnderlyingPrimitiveType.Points, 1, typeof(ShipQuadPointDynamic), new ushort[] { 0 })]
public struct ShipQuadPointDynamic
{
	[VertexField(Semantic.Color, 0)]
	public Color Color;

	[VertexField(Semantic.TextureCoordinate, 2)]
	public float Intensity;
}
