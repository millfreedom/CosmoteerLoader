using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Particles.Renderers;

namespace Cosmoteer.Simulation.MediaEffects.ParticleRenderers;

/// <summary>
/// Contains graphics arrays containing lit particle quad geometry.
/// </summary>
internal class LitParticleGeometry : StandardParticleGeometry
{
	[StructLayout(LayoutKind.Sequential, Pack = 4)]
	public struct LightNormalVert
	{
		[VertexField(Semantic.Normal, 0)]
		public Vector3 LightNormal;
	}

	[CustomPrimitive(UnderlyingPrimitiveType.Triangles, 2, typeof(LightNormalVert), new ushort[] { 0, 1, 2, 1, 3, 2 })]
	public struct LightNormalQuad
	{
		public LightNormalVert V1;

		public LightNormalVert V2;

		public LightNormalVert V3;

		public LightNormalVert V4;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public LightNormalQuad(Vector3 lightNormal)
		{
			V1.LightNormal = lightNormal;
			V2.LightNormal = lightNormal;
			V3.LightNormal = lightNormal;
			V4.LightNormal = lightNormal;
		}
	}

	public GraphicsArray<LightNormalQuad>? LightNormalQuads;

	/// <summary>
	/// Releases the unmanaged resources allocated by this object.
	/// </summary>
	public override void Dispose()
	{
		base.Dispose();
		LightNormalQuads?.Dispose();
	}
}
