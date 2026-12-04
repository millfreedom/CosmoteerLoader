using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Simulation.Overlays;

/// <summary>
/// Vertex information that contains a location, color, UV, and pivot point.
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
[CustomPrimitive(UnderlyingPrimitiveType.Points, 1, typeof(PivotVert), new ushort[] { 0 })]
public struct PivotVert
{
	[VertexField(Semantic.Position, 0)]
	public Vector3 Location;

	[VertexField(Semantic.Position, 1)]
	public Vector2 Pivot;

	[VertexField(Semantic.Color, 0)]
	public Color Color;

	[VertexField(Semantic.TextureCoordinate, 0)]
	public Vector2 TextureUV;

	/// <summary>
	/// Initializes a new PivotVert.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public PivotVert(Vector3 location, Vector2 pivot, Color color)
	{
		Location = location;
		Pivot = pivot;
		Color = color;
		TextureUV = Vector2.Zero;
	}

	/// <summary>
	/// Initializes a new PivotVert.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public PivotVert(Vector3 location, Vector2 pivot, Color color, Vector2 textureUV)
	{
		Location = location;
		Pivot = pivot;
		Color = color;
		TextureUV = textureUV;
	}
}
