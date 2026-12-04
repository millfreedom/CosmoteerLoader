using System;
using Halfling.Geometry;
using Halfling.Scene2D;

namespace Cosmoteer.Simulation.Cameras;

/// <summary>
/// Implements IFrameOfRotation by wrapping another IFrameOfRotation but prevents it from ever being canceled.
/// </summary>
internal class UnbreakableFrameOfRotation : IFrameOfRotation
{
	private readonly IFrameOfRotation _frameOfRotation;

	/// <summary>
	/// Gets the world-relative rotation of this frame of reference.
	/// </summary>
	public Direction WorldRotation => _frameOfRotation.WorldRotation;

	/// <summary>
	/// Gets the frame-relative rotation which should be considered "zeroed".
	/// </summary>
	public Direction FRZeroRotation => _frameOfRotation.FRZeroRotation;

	/// <summary>
	/// Gets whether this object is "significant".
	/// Objects that were significant and become insignificant will automatically lose focus.
	/// </summary>
	bool IFrameOfRotation.IsSignificant => true;

	/// <summary>
	/// Invoked when the world-relative rotation of this frame of reference has changed.
	/// </summary>
	public event EventHandler<EventArgs> WorldRotationChanged
	{
		add
		{
			_frameOfRotation.WorldRotationChanged += value;
		}
		remove
		{
			_frameOfRotation.WorldRotationChanged -= value;
		}
	}

	/// <summary>
	/// Creates a new UnbreakableFrameOfRotation that wraps the specified existing IFrameOfRotation.
	/// </summary>
	public UnbreakableFrameOfRotation(IFrameOfRotation frameOfRotation)
	{
		if (frameOfRotation == null)
		{
			throw new ArgumentNullException("frameOfRotation");
		}
		_frameOfRotation = frameOfRotation;
	}

	/// <summary>
	/// Returns whether this frame of rotation currently exists in the specified scene and should be followed.
	/// </summary>
	bool IFrameOfRotation.ExistsInScene(SceneRoot scene)
	{
		return _frameOfRotation.ExistsInScene(scene);
	}

	/// <summary>
	/// Given the specified view controller, returns whether this frame of reference should be canceled.
	/// </summary>
	bool IFrameOfRotation.ShouldCancel(BaseViewController viewController)
	{
		return false;
	}
}
