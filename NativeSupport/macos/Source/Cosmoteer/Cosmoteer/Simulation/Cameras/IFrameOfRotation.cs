using System;
using Halfling.Geometry;
using Halfling.Scene2D;

namespace Cosmoteer.Simulation.Cameras;

/// <summary>
/// Exposes methods that allow an object to act as a "frame of rotation" for a view controller,
/// causing the view using the frame of rotation to rotate as the object rotates.
/// </summary>
internal interface IFrameOfRotation
{
	/// <summary>
	/// Gets the world-relative rotation of this frame of reference.
	/// </summary>
	Direction WorldRotation { get; }

	/// <summary>
	/// Gets whether this object is "significant".
	/// Objects that were significant and become insignificant will automatically lose focus.
	/// </summary>
	bool IsSignificant { get; }

	/// <summary>
	/// Gets the frame-relative rotation which should be considered "zeroed".
	/// </summary>
	Direction FRZeroRotation { get; }

	/// <summary>
	/// Invoked when the world-relative rotation of this frame of reference has changed.
	/// </summary>
	event EventHandler<EventArgs> WorldRotationChanged;

	/// <summary>
	/// Returns whether this frame of rotation currently exists in the specified scene and should be followed.
	/// </summary>
	bool ExistsInScene(SceneRoot scene);

	/// <summary>
	/// Given the specified view controller, returns whether this frame of reference should be canceled.
	/// </summary>
	bool ShouldCancel(BaseViewController viewController);
}
