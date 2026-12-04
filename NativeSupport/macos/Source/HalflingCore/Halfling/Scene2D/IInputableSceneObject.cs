using Halfling.Geometry;

namespace Halfling.Scene2D;

/// <summary>
/// Exposes methods that allow an object in a scene to handle user input.
/// </summary>
public interface IInputableSceneObject
{
	/// <summary>
	/// Lets this scene object handle user input.
	/// </summary>
	void Input(Vector2 worldMouseLoc, SceneViewport viewport, SceneRoot root);
}
