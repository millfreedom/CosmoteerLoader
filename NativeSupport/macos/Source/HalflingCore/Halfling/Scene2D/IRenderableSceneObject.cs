using Halfling.Geometry;

namespace Halfling.Scene2D;

/// <summary>
/// Exposes methods that allow an object in a scene to be rendered.
/// </summary>
public interface IRenderableSceneObject
{
	/// <summary>
	/// Gets the ordered bucket in which this object is rendered.
	/// </summary>
	int RenderBucket { get; }

	/// <summary>
	/// Gets or the layer used to determine whether this object is rendered.
	/// </summary>
	int RenderLayer { get; }

	/// <summary>
	/// Draws this scene object onto the screen.
	/// </summary>
	void Draw(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect);
}
