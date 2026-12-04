using System.Runtime.InteropServices;
using Halfling.Graphics;

namespace Cosmoteer.Ships.Rendering;

/// <summary>
/// Stores frequently changing data for cycling indicator sprites. Intended to be interleaved with <see cref="T:Cosmoteer.Ships.Rendering.AtlasVert" />.
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
public struct IndicatorVertDynamic
{
	[VertexField(Semantic.Position, 4)]
	public int CycleOffset;

	[VertexField(Semantic.Position, 5)]
	public int CycleSiblingCount;
}
