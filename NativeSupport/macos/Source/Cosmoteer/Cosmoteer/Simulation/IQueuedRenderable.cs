using Halfling.Geometry;
using Halfling.Scene2D;

namespace Cosmoteer.Simulation;

/// <summary>
/// Allows the implementing object to be queued for later rendering.
/// </summary>
internal interface IQueuedRenderable
{
	/// <summary>
	/// Draws this object to the screen.
	/// </summary>
	void Draw(SceneViewport viewport, SceneCamera camera, RotRect viewRect, int bucket);
}
