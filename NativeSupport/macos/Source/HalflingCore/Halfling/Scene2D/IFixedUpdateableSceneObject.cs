using Halfling.Timing;

namespace Halfling.Scene2D;

/// <summary>
/// Exposes methods that allow an object in a scene to be updated at a fixed frequency.
/// </summary>
public interface IFixedUpdateableSceneObject
{
	/// <summary>
	/// Updates this scene object at a fixed interval.
	/// </summary>
	void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root);
}
