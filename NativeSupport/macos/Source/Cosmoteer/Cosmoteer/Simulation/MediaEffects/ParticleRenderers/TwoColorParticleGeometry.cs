using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Halfling.Graphics;
using Halfling.Particles.Renderers;

namespace Cosmoteer.Simulation.MediaEffects.ParticleRenderers;

/// <summary>
/// Contains graphics arrays containing two-color particle quad geometry.
/// </summary>
internal class TwoColorParticleGeometry : StandardParticleGeometry
{
	[StructLayout(LayoutKind.Sequential, Pack = 4)]
	public struct Color2Vert
	{
		[VertexField(Semantic.Color, 1)]
		public Color Color2;
	}

	[CustomPrimitive(UnderlyingPrimitiveType.Triangles, 2, typeof(Color2Vert), new ushort[] { 0, 1, 2, 1, 3, 2 })]
	public struct Color2Quad
	{
		public Color2Vert V1;

		public Color2Vert V2;

		public Color2Vert V3;

		public Color2Vert V4;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public Color2Quad(Color color2)
		{
			V1.Color2 = color2;
			V2.Color2 = color2;
			V3.Color2 = color2;
			V4.Color2 = color2;
		}
	}

	public GraphicsArray<Color2Quad>? Color2Quads;

	/// <summary>
	/// Releases the unmanaged resources allocated by this object.
	/// </summary>
	public override void Dispose()
	{
		base.Dispose();
		Color2Quads?.Dispose();
	}
}
