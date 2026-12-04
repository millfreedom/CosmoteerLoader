using System;
using System.Collections.Generic;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Rendering;
using Halfling.Geometry;
using Halfling.Scene2D;

namespace Cosmoteer.Simulation;

/// <summary>
/// Renders a single stage of all visible ships.
/// </summary>
/// <remarks>
/// This is a bit of a hack so that ship stages can be rendered in the proper order without having to cull ships
/// multiple times or have multiple renderer components.
/// </remarks>
internal class ShipStageRenderer : SimComponent
{
	private readonly ShipRenderStage _stage;

	private readonly List<ShipRenderer> _toRender = new List<ShipRenderer>();

	/// <summary>
	/// Creates a new ShipStageRenderer that renders the specified stage.
	/// </summary>
	public ShipStageRenderer(SimRoot sim, ShipRenderStage stage)
		: base(sim)
	{
		_stage = stage;
		RenderBucket = GetRenderBucket(stage);
		RenderLayer = 1;
		sim.Components.Add(this);
	}

	/// <summary>
	/// Queues the specified ShipRenderer to be rendered this frame.
	/// Once the ships are rendered, the queue will be cleared and ships must be re-inserted next frame.
	/// </summary>
	public void QueueRender(ShipRenderer sr)
	{
		if (sr == null)
		{
			throw new ArgumentNullException("sr");
		}
		_toRender.Add(sr);
	}

	/// <summary>
	/// Draws this component onto the screen. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's BoundedRenderables or UnboundedRenderables containers.
	/// </summary>
	protected override void Draw(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		bool suppressIndicators = Game == null || (Game.Gui.ShipGui.HasOpenToolbox && (!Game.Gui.ShipGui.BuildToolbox.SelfActive || Game.Gui.ShipGui.BuildToolbox.IsEditingBlueprints));
		for (int i = 0; i < _toRender.Count; i++)
		{
			_toRender[i].DrawStage(_stage, suppressIndicators);
		}
		_toRender.Clear();
	}

	/// <summary>
	/// Returns the render bucket appropriate for the specified stage.
	/// </summary>
	private static int GetRenderBucket(ShipRenderStage stage)
	{
		return stage switch
		{
			ShipRenderStage.Lowest => -1001, 
			ShipRenderStage.Low => 0, 
			ShipRenderStage.Middle => 98, 
			ShipRenderStage.Crew => 99, 
			ShipRenderStage.High => 1150, 
			ShipRenderStage.Highest => 3180, 
			ShipRenderStage.Indicators => 3999, 
			_ => throw new NotSupportedException($"Unknown ShipRenderStage '{stage}'."), 
		};
	}
}
