using System;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Particles;
using Halfling.Scene2D;
using Halfling.Scene2D.Particles;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Extends SceneParticleSystem to support Cosmoteer-specific particle effects.
/// </summary>
internal class SimParticleSystem : SceneParticleSystem
{
	/// <summary>
	/// Gets the simulation that owns this particle system.
	/// </summary>
	public SimRoot? Sim => RootNode as SimRoot;

	/// <summary>
	/// Gets or sets whether the front buffer should be captured before this particle system is rendered.
	/// </summary>
	public bool CaptureFrontBuffer { get; set; }

	/// <summary>
	/// Gets or sets the <see cref="T:Cosmoteer.Simulation.MediaEffects.MediaEffectParams" /> set for the DataStack on update.
	/// </summary>
	public MediaEffectParams? DataStackParams { get; set; }

	/// <summary>
	/// Creates a new SimParticleSystem.
	/// </summary>
	public SimParticleSystem(GraphicsManager gfx, ParticleSystemDef def, bool captureBackBuffer)
		: base(gfx, def)
	{
		CaptureFrontBuffer = captureBackBuffer;
		RenderLayer = 8;
	}

	/// <summary>
	/// Updates this component's logic. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's Updateables collection.
	/// </summary>
	protected override void Update(SceneRoot root)
	{
		if (Sim != null)
		{
			using (DataStack.PushStackFrame(Sim))
			{
				if (DataStackParams != null)
				{
					DataStack.Set(DataStackParams);
				}
				base.Update(root);
				return;
			}
		}
		base.Update(root);
	}

	/// <summary>
	/// Draws this component onto the screen. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's BoundedRenderables or UnboundedRenderables containers.
	/// </summary>
	protected override void Draw(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		if (CaptureFrontBuffer)
		{
			Texture tex = BackBuffer.Capture(RenderBucket, Sim?.Rendering.IsRenderingMiniview ?? false);
			App.Graphics.SetTexture(ShaderConstantIDs.CapturedBackBuffer, tex);
		}
		if (Sim != null)
		{
			using (DataStack.PushStackFrame(Sim))
			{
				base.Draw(viewport, camera, root, viewRect);
				return;
			}
		}
		base.Draw(viewport, camera, root, viewRect);
	}

	/// <summary>
	/// When overriden, can be used to execute thread-unsafe action on the main scene thread.
	/// </summary>
	protected override void ExecuteOnSceneThread(Action action)
	{
		if (Sim != null)
		{
			Sim.EnqueueNonDeterministic(action);
		}
		else
		{
			action();
		}
	}
}
