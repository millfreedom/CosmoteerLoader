using System.Runtime.InteropServices;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Ships.Rendering;

/// <summary>
/// Stores frequently-changing quad information for crew sprites.
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
[CustomPrimitive(UnderlyingPrimitiveType.Triangles, 2, typeof(CrewVertDynamic), new ushort[] { 0, 1, 2, 1, 3, 2 })]
internal struct CrewQuadDynamic
{
	public CrewVertDynamic V1;

	public CrewVertDynamic V2;

	public CrewVertDynamic V3;

	public CrewVertDynamic V4;

	public CrewQuadDynamic(Vector2 center, float rot, Vector2 fromCenterOffset, float fromRotOffset, float crewTime, Vector3 lightNormal)
	{
		V1.Center = new Vector3(in center, rot);
		V1.FromOffset = new Vector3(in fromCenterOffset, fromRotOffset);
		V1.CrewTime = crewTime;
		V1.LightNormal = lightNormal;
		V2 = V1;
		V3 = V1;
		V4 = V1;
	}
}
