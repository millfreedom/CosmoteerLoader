using Halfling;
using Halfling.Developer.Editing;
using Halfling.Graphics;
using Halfling.Particles;
using Halfling.Particles.Renderers;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects.ParticleRenderers;

/// <summary>
/// Renders particles to the light buffer, if possible.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "LightQuadRenderer")]
internal class LightParticleQuadRenderer : StandardParticleQuadRenderer
{
	/// <summary>
	/// Will be called when the particle geometry should be rendered.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data.</param>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	/// <param name="count">The number of particles in the system to be rendered.</param>
	protected override void DrawGeometry(GraphicsManager gfx, ParticleSystemState state, StandardParticleGeometry geometry, int count)
	{
		if (DataStack.TryGetValue<SimRoot>(out var sim))
		{
			RenderTarget lightBuffer = sim.Rendering.LightBuffer;
			if (lightBuffer != null)
			{
				using (App.Graphics.PushRenderTarget(lightBuffer))
				{
					base.DrawGeometry(gfx, state, geometry, count);
					return;
				}
			}
		}
		base.DrawGeometry(gfx, state, geometry, count);
	}
}
