using Halfling.Events;
using Halfling.Geometry;
using Halfling.Scene2D;

namespace Cosmoteer.Simulation.Cameras;

/// <summary>
/// Implements IFocusTarget as a single point that is unchanging relative to a frame of reference.
/// </summary>
internal class FixedPointFocusTarget : IFocusTarget
{
	/// <summary>
	/// Gets the location of this object relative to its FrameOfReference.
	/// </summary>
	public Vector2 Location { get; private set; }

	/// <summary>
	/// Gets the frame of reference in which this target's location is unchanging,
	/// or null if it uses the root frame of reference.
	/// </summary>
	public IFrameOfReference? FrameOfReference { get; private set; }

	/// <summary>
	/// Gets the world-relative location of this object.
	/// </summary>
	public Vector2 WorldCenter => FrameOfReference?.TransformPointToWorld(Location) ?? Location;

	/// <summary>
	/// Gets the world-relative velocity of this object.
	/// </summary>
	public Vector2 WorldVelocity => FrameOfReference?.GetVelocityAtWorldPoint(WorldCenter) ?? Vector2.Zero;

	/// <summary>
	/// Gets whether this object is "significant".
	/// Objects that were significant and become insignificant will automatically lose focus.
	/// </summary>
	bool IFocusTarget.IsSignificant => true;

	/// <summary>
	/// Creates a new FixedPointFocusTarget that focuses the view on the specified point relative to the specified frame of reference, or relative to the world if no frame is specified.
	/// </summary>
	/// <param name="viewController">If specified, changes to the view controller's frame of reference will cause this target's frame of reference to revert to the root.</param>
	public FixedPointFocusTarget(Vector2 location, IFrameOfReference? frameOfReference = null, BaseViewController? viewController = null)
	{
		Location = location;
		FrameOfReference = frameOfReference;
		if (viewController != null)
		{
			WeakEventHandler.Subscribe<BaseViewController, ValueChangedEventArgs<IFrameOfReference>>(viewController, "FrameOfReferenceChanged", OnFrameOfReferenceChanged);
		}
	}

	/// <summary>
	/// Returns whether this object currently exists in the specified scene and should be followed.
	/// </summary>
	bool IFocusTarget.ExistsInScene(SceneRoot scene)
	{
		return true;
	}

	/// <summary>
	/// Called when the view controller's frame of reference has changed.
	/// </summary>
	private void OnFrameOfReferenceChanged(object? sender, ValueChangedEventArgs<IFrameOfReference?> e)
	{
		Vector2 worldLoc = e.OldValue?.TransformPointToWorld(Location) ?? Location;
		Location = e.NewValue?.TransformPointFromWorld(worldLoc) ?? worldLoc;
		FrameOfReference = e.NewValue;
	}
}
