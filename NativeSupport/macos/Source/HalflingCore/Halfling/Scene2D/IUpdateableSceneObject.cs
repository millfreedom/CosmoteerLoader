namespace Halfling.Scene2D;

/// <summary>
/// Exposes methods that allow an object in a scene to be updated.
/// </summary>
public interface IUpdateableSceneObject
{
	/// <summary>
	/// Updates this scene object.
	/// </summary>
	void Update(SceneRoot root);
}
