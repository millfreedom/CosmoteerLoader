using System;
using Halfling.Geometry;
using Halfling.Scene2D;

namespace Cosmoteer.Simulation.Cameras;

/// <summary>
/// Exposes methods that allow an object to act as a "frame or reference" for a view controller,
/// causing the view using the frame of reference to move as the object moves.
/// </summary>
internal interface IFrameOfReference
{
	/// <summary>
	/// Gets the world relative location of this frame of reference.
	/// </summary>
	Vector2 WorldLocation { get; }

	/// <summary>
	/// Gets the world relative rotation of this frame of reference.
	/// </summary>
	Direction WorldRotation { get; }

	/// <summary>
	/// Gets the rotation of this frame of reference.
	/// </summary>
	Direction Rotation { get; }

	/// <summary>
	/// Gets whether this object is "significant".
	/// Objects that were significant and become insignificant will automatically lose focus.
	/// </summary>
	bool IsSignificant { get; }

	/// <summary>
	/// Gets whether the player can zoom in-and-out relative to the mouse cursor when this frame of reference is active.
	/// </summary>
	bool AllowZoomAtCursor { get; }

	/// <summary>
	/// Gets the frame of reference to use for the selection rect.
	/// </summary>
	IFrameOfReference SelectionRectFrameOfReference { get; }

	/// <summary>
	/// Invoked when the world transform of this frame of reference has changed.
	/// </summary>
	event EventHandler<EventArgs> WorldTransformChanged;

	/// <summary>
	/// Returns whether this frame of reference currently exists in the specified scene and should be followed.
	/// </summary>
	bool ExistsInScene(SceneRoot scene);

	/// <summary>
	/// Given the specified view controller, returns whether this frame of reference should be canceled.
	/// </summary>
	bool ShouldCancel(BaseViewController viewController);

	/// <summary>
	/// Transforms the specified frame-relative point to a world-relative point.
	/// </summary>
	Vector2 TransformPointToWorld(Vector2 point);

	/// <summary>
	/// Transforms the specified world-relative point to a frame-relative point.
	/// </summary>
	Vector2 TransformPointFromWorld(Vector2 point);

	/// <summary>
	/// Transforms the specified positionless frame-relative offset to a world-relative offset.
	/// </summary>
	Vector2 TransformOffsetToWorld(Vector2 offset);

	/// <summary>
	/// Transforms the specified positionless world-relative offset to a frame-relative offset.
	/// </summary>
	Vector2 TransformOffsetFromWorld(Vector2 offset);

	/// <summary>
	/// Returns the world-relative velocity of this frame-of-refence at the specified world-relative point.
	/// </summary>
	Vector2 GetVelocityAtWorldPoint(Vector2 point);

	/// <summary>
	/// Transforms the specified shape from frame-relative coordinates to world-relative coordinates.
	/// </summary>
	T TransformShapeToWorld<T>(T shape) where T : IShape;

	/// <summary>
	/// Transforms the specified shape from world-relative coordinates to frame-relative coordinates.
	/// </summary>
	T TransformShapeFromWorld<T>(T shape) where T : IShape;

	/// <summary>
	/// Transforms the specified frame-relative scale to a world-relative scale.
	/// </summary>
	float TransformScaleToWorld(float scale);

	/// <summary>
	/// Transforms the specified world-relative scale to a frame-relative scale.
	/// </summary>
	float TransformScaleFromWorld(float scale);
}
