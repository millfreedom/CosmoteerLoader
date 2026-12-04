using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Particles;
using Halfling.Particles.Renderers;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.MediaEffects.ParticleRenderers;

/// <summary>
/// Renders particles as lit quads.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "LitQuadRenderer")]
internal class LitParticleQuadRenderer : StandardParticleQuadRenderer<LitParticleGeometry>
{
	/// <summary>
	/// Gets or sets the data that stores the particle locations.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Light Normal (In, Vector3)")]
	public ParticleDataID LightNormalIn { get; set; } = ParticleDataID.Allocate("light_normal");

	/// <summary>
	/// Gets or sets the shader used when rendering to the diffuse target.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public Shader? DiffuseShader { get; set; }

	/// <summary>
	/// Gets or sets the shader used when rendering to the normals target.
	/// </summary>
	[Serialize]
	[Editable]
	public Shader NormalsShader { get; set; }

	/// <summary>
	/// Will be called when an object that stores and rendered particle geometry needs to be created.
	/// </summary>
	/// <param name="count">The initial number of particles needing geometry.</param>
	protected override LitParticleGeometry CreateGeometry(GraphicsManager gfx, int count)
	{
		return new LitParticleGeometry();
	}

	/// <summary>
	/// Will be called before the particle geometry is updated. Unlike UpdateGeometry(),
	/// PreUpdateGeometry() will not be multi-threaded.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data.</param>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	protected override void PreUpdateGeometry(GraphicsManager gfx, ParticleSystemState state, LitParticleGeometry geometry)
	{
		base.PreUpdateGeometry(gfx, state, geometry);
		StandardParticleQuadRenderer<LitParticleGeometry>.UpdateGraphicsArray(gfx, ref geometry.LightNormalQuads, state.ParticleCount, dynamicDiscard: false, default);
	}

	/// <summary>
	/// Will be called when the particle geometry should be updated.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data.</param>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	/// <param name="startIndex">The index of the first particle geometry to update.</param>
	/// <param name="count">The number of particles geometries to update.</param>
	protected unsafe override void UpdateGeometry(GraphicsManager gfx, ParticleSystemState state, LitParticleGeometry geometry, int startIndex, int count)
	{
		base.UpdateGeometry(gfx, state, geometry, startIndex, count);
		Vector3* lightNormalData = (Vector3*)state.GetParticleData(LightNormalIn, ParticleDataType.Vector3) + startIndex;
		LitParticleGeometry.LightNormalQuad* lightNormalQuads = geometry.LightNormalQuads.GetUnsafeTempPointer(readOnly: false) + startIndex;
		for (int i = 0; i < count; i++)
		{
			ref LitParticleGeometry.LightNormalQuad q = ref lightNormalQuads[i];
			Vector3 ln = lightNormalData[i];
			q.V1.LightNormal = ln;
			q.V2.LightNormal = ln;
			q.V3.LightNormal = ln;
			q.V4.LightNormal = ln;
		}
	}

	/// <summary>
	/// Will be called when the particle geometry should be rendered.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data.</param>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	/// <param name="count">The number of particles in the system to be rendered.</param>
	protected override void DrawGeometryImpl(GraphicsManager gfx, ParticleSystemState state, LitParticleGeometry geometry, int count)
	{
		_Draw();
		if (DataStack.TryGetValue<SimRoot>(out var sim) && (sim.Rendering.NormalsTarget != null || sim.Rendering.DiffuseTarget != null))
		{
			RenderTarget oldRenderTarget = App.Graphics.RenderTarget;
			if (sim.Rendering.NormalsTarget != null)
			{
				App.Graphics.SetTexture(ShaderConstantIDs.NormalsTarget, null);
				App.Graphics.RenderTarget = sim.Rendering.NormalsTarget;
				App.Graphics.Shader = NormalsShader;
				_Draw();
			}
			if (sim.Rendering.DiffuseTarget != null)
			{
				App.Graphics.SetTexture(ShaderConstantIDs.DiffuseTarget, null);
				App.Graphics.RenderTarget = sim.Rendering.DiffuseTarget;
				App.Graphics.Shader = DiffuseShader ?? StandardParticleQuadRenderer<LitParticleGeometry>.DefaultParticleShader;
				_Draw();
			}
			App.Graphics.RenderTarget = oldRenderTarget;
			if (sim.Rendering.NormalsTarget != null)
			{
				App.Graphics.SetTexture(ShaderConstantIDs.NormalsTarget, sim.Rendering.NormalsTarget);
			}
			if (sim.Rendering.DiffuseTarget != null)
			{
				App.Graphics.SetTexture(ShaderConstantIDs.DiffuseTarget, sim.Rendering.DiffuseTarget);
			}
		}
		void _Draw()
		{
			gfx.DrawInterleaved(geometry.CenterQuads, geometry.ScaleQuads, geometry.RotQuads, geometry.ColorQuads, geometry.UvQuads, geometry.OffsetQuads, geometry.LightNormalQuads, 0, count);
		}
	}
}
