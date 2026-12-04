using Halfling.Geometry;
using Halfling.Scene2D;

namespace Cosmoteer.Simulation;

/// <summary>
/// Allows rendering of a particular bucket to be hooked.
/// </summary>
internal class RenderHook : SceneComponent
{
	/// <summary>
	/// Creates a new RenderHook.
	/// </summary>
	public RenderHook(int bucket, int layer = 0)
	{
		RenderBucket = bucket;
		RenderLayer = layer;
	}

	/// <summary>
	/// Draws this component onto the screen. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's BoundedRenderables or UnboundedRenderables containers.
	/// </summary>
	protected override void Draw(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
	}
}
