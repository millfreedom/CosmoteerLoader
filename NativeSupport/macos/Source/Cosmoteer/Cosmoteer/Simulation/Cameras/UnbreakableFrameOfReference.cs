using System;
using Halfling.Geometry;
using Halfling.Scene2D;

namespace Cosmoteer.Simulation.Cameras;

/// <summary>
/// Implements IFrameOfReference by wrapping another IFrameOfReference but prevents it from ever being canceled.
/// </summary>
internal class UnbreakableFrameOfReference : IFrameOfReference
{
	private readonly IFrameOfReference _frameOfReference;

	public Vector2 WorldLocation => _frameOfReference.WorldLocation;

	public Direction WorldRotation => _frameOfReference.WorldRotation;

	/// <summary>
	/// Gets the rotation of this frame of reference.
	/// </summary>
	public Direction Rotation => _frameOfReference.Rotation;

	/// <summary>
	/// Gets whether this object is "significant".
	/// Objects that were significant and become insignificant will automatically lose focus.
	/// </summary>
	bool IFrameOfReference.IsSignificant => true;

	/// <summary>
	/// Gets whether the player can zoom in-and-out relative to the mouse cursor when this frame of reference is active.
	/// </summary>
	bool IFrameOfReference.AllowZoomAtCursor => true;

	/// <summary>
	/// Gets the frame of reference to use for the selection rect.
	/// </summary>
	IFrameOfReference IFrameOfReference.SelectionRectFrameOfReference => this;

	/// <summary>
	/// Invoked when the world transform of this frame of reference has changed.
	/// </summary>
	public event EventHandler<EventArgs> WorldTransformChanged
	{
		add
		{
			_frameOfReference.WorldTransformChanged += value;
		}
		remove
		{
			_frameOfReference.WorldTransformChanged -= value;
		}
	}

	/// <summary>
	/// Creates a new UnbreakableFrameOfReference that wraps the specified existing IFrameOfReference.
	/// </summary>
	public UnbreakableFrameOfReference(IFrameOfReference frameOfReference)
	{
		if (frameOfReference == null)
		{
			throw new ArgumentNullException("frameOfReference");
		}
		_frameOfReference = frameOfReference;
	}

	/// <summary>
	/// Returns whether this frame of reference currently exists in the specified scene and should be followed.
	/// </summary>
	bool IFrameOfReference.ExistsInScene(SceneRoot scene)
	{
		return _frameOfReference.ExistsInScene(scene);
	}

	/// <summary>
	/// Given the specified view controller, returns whether this frame of reference should be canceled.
	/// </summary>
	bool IFrameOfReference.ShouldCancel(BaseViewController viewController)
	{
		return false;
	}

	/// <summary>
	/// Transforms the specified frame-relative point to a world-relative point.
	/// </summary>
	public Vector2 TransformPointToWorld(Vector2 point)
	{
		return _frameOfReference.TransformPointToWorld(point);
	}

	/// <summary>
	/// Transforms the specified world-relative point to a frame-relative point.
	/// </summary>
	public Vector2 TransformPointFromWorld(Vector2 point)
	{
		return _frameOfReference.TransformPointFromWorld(point);
	}

	/// <summary>
	/// Transforms the specified positionless frame-relative offset to a world-relative offset.
	/// </summary>
	public Vector2 TransformOffsetToWorld(Vector2 offset)
	{
		return _frameOfReference.TransformOffsetToWorld(offset);
	}

	/// <summary>
	/// Transforms the specified positionless world-relative offset to a frame-relative offset.
	/// </summary>
	public Vector2 TransformOffsetFromWorld(Vector2 offset)
	{
		return _frameOfReference.TransformOffsetFromWorld(offset);
	}

	/// <summary>
	/// Returns the world-relative velocity of this frame-of-refence at the specified world-relative point.
	/// </summary>
	public Vector2 GetVelocityAtWorldPoint(Vector2 point)
	{
		return _frameOfReference.GetVelocityAtWorldPoint(point);
	}

	/// <summary>
	/// Transforms the specified shape from frame-relative coordinates to world-relative coordinates.
	/// </summary>
	public T TransformShapeToWorld<T>(T shape) where T : IShape
	{
		return _frameOfReference.TransformShapeToWorld(shape);
	}

	/// <summary>
	/// Transforms the specified shape from world-relative coordinates to frame-relative coordinates.
	/// </summary>
	public T TransformShapeFromWorld<T>(T shape) where T : IShape
	{
		return _frameOfReference.TransformShapeFromWorld(shape);
	}

	/// <summary>
	/// Transforms the specified frame-relative scale to a world-relative scale.
	/// </summary>
	public float TransformScaleToWorld(float scale)
	{
		return _frameOfReference.TransformScaleToWorld(scale);
	}

	/// <summary>
	/// Transforms the specified world-relative scale to a frame-relative scale.
	/// </summary>
	public float TransformScaleFromWorld(float scale)
	{
		return _frameOfReference.TransformScaleFromWorld(scale);
	}
}
