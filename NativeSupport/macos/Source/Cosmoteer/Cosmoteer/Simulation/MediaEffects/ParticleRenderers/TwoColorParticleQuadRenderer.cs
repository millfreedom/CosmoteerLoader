using Halfling.Developer.Editing;
using Halfling.Graphics;
using Halfling.Particles;
using Halfling.Particles.Renderers;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects.ParticleRenderers;

/// <summary>
/// Renders particles with two color inputs for the shader to use.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "TwoColorQuadRenderer")]
internal class TwoColorParticleQuadRenderer : StandardParticleQuadRenderer<TwoColorParticleGeometry>
{
	/// <summary>
	/// Gets or sets the data that stores the 2nd set of particle colors.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Color2 (In, Color)")]
	public ParticleDataID Color2In { get; set; } = ParticleDataID.Allocate("color2");

	/// <summary>
	/// Will be called when an object that stores and rendered particle geometry needs to be created.
	/// </summary>
	/// <param name="count">The initial number of particles needing geometry.</param>
	protected override TwoColorParticleGeometry CreateGeometry(GraphicsManager gfx, int count)
	{
		return new TwoColorParticleGeometry();
	}

	/// <summary>
	/// Will be called before the particle geometry is updated. Unlike UpdateGeometry(),
	/// PreUpdateGeometry() will not be multi-threaded.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data.</param>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	protected override void PreUpdateGeometry(GraphicsManager gfx, ParticleSystemState state, TwoColorParticleGeometry geometry)
	{
		base.PreUpdateGeometry(gfx, state, geometry);
		StandardParticleQuadRenderer<TwoColorParticleGeometry>.UpdateGraphicsArray(gfx, ref geometry.Color2Quads, state.ParticleCount, dynamicDiscard: false, default);
	}

	/// <summary>
	/// Will be called when the particle geometry should be updated.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data.</param>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	/// <param name="startIndex">The index of the first particle geometry to update.</param>
	/// <param name="count">The number of particles geometries to update.</param>
	protected unsafe override void UpdateGeometry(GraphicsManager gfx, ParticleSystemState state, TwoColorParticleGeometry geometry, int startIndex, int count)
	{
		base.UpdateGeometry(gfx, state, geometry, startIndex, count);
		Color* color2Data = (Color*)state.GetParticleData(Color2In, ParticleDataType.Color) + startIndex;
		TwoColorParticleGeometry.Color2Quad* color2Quads = geometry.Color2Quads.GetUnsafeTempPointer(readOnly: false) + startIndex;
		for (int i = 0; i < count; i++)
		{
			ref TwoColorParticleGeometry.Color2Quad q = ref color2Quads[i];
			Color c = color2Data[i];
			q.V1.Color2 = c;
			q.V2.Color2 = c;
			q.V3.Color2 = c;
			q.V4.Color2 = c;
		}
	}

	/// <summary>
	/// Will be called when the particle geometry should be rendered.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data.</param>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	/// <param name="count">The number of particles in the system to be rendered.</param>
	protected override void DrawGeometryImpl(GraphicsManager gfx, ParticleSystemState state, TwoColorParticleGeometry geometry, int count)
	{
		gfx.DrawInterleaved(geometry.CenterQuads, geometry.ScaleQuads, geometry.RotQuads, geometry.ColorQuads, geometry.UvQuads, geometry.OffsetQuads, geometry.Color2Quads, 0, count);
	}
}
