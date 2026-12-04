using System.Runtime.InteropServices;
using Halfling.Graphics;

namespace Cosmoteer.Ships.Rendering;

/// <summary>
/// Stores frequently changing data for cycling indicator sprites. Intended to be interleaved with <see cref="T:Cosmoteer.Ships.Rendering.AtlasQuad" />.
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
[CustomPrimitive(UnderlyingPrimitiveType.Triangles, 2, typeof(IndicatorVertDynamic), new ushort[] { 0, 1, 2, 1, 3, 2 })]
public struct IndicatorQuadDynamic
{
	public IndicatorVertDynamic V1;

	public IndicatorVertDynamic V2;

	public IndicatorVertDynamic V3;

	public IndicatorVertDynamic V4;

	public IndicatorQuadDynamic(int cycleOffset, int cycleSiblingCount)
	{
		V1 = new IndicatorVertDynamic
		{
			CycleOffset = cycleOffset,
			CycleSiblingCount = cycleSiblingCount
		};
		V2 = V1;
		V3 = V1;
		V4 = V1;
	}
}
