using System.Runtime.InteropServices;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Ships.Rendering;

/// <summary>
/// Stores frequently-changing vertex information for crew sprites.
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
internal struct CrewVertDynamic
{
	[VertexField(Semantic.Position, 1)]
	public Vector3 Center;

	[VertexField(Semantic.Position, 2)]
	public Vector3 FromOffset;

	[VertexField(Semantic.Position, 3)]
	public float CrewTime;

	[VertexField(Semantic.Normal, 0)]
	public Vector3 LightNormal;
}
