using Halfling.Geometry;
using Halfling.Scene2D;

namespace Cosmoteer.Simulation.Cameras;

/// <summary>
/// Exposes methods that allow a view controller to focus on and track the movement of a game object.
/// </summary>
internal interface IFocusTarget
{
	/// <summary>
	/// Gets the world-relative location of this object.
	/// </summary>
	Vector2 WorldCenter { get; }

	/// <summary>
	/// Gets the world-relative velocity of this object.
	/// </summary>
	Vector2 WorldVelocity { get; }

	/// <summary>
	/// Gets whether this object is "significant".
	/// Objects that were significant and become insignificant will automatically lose focus.
	/// </summary>
	bool IsSignificant { get; }

	/// <summary>
	/// Returns whether this object currently exists in the specified scene and should be followed.
	/// </summary>
	bool ExistsInScene(SceneRoot scene);
}
