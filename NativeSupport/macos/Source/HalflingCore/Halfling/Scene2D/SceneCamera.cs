using System;
using System.Collections.Generic;
using System.Threading;
using Halfling.Geometry;
using Halfling.Performance;

namespace Halfling.Scene2D;

/// <summary>
/// A component referenced by a SceneViewport and whose location, orientation, scale,
/// and other properties determine what is rendered into the SceneViewport and how.
/// </summary>
public class SceneCamera : SceneComponent
{
	private static readonly SparseEventKey E_CAMERA_TRANSFORM_CHANGED = new SparseEventKey();

	private readonly Lock _cacheLock = new Lock();

	private Matrix _cachedCameraTransform;

	private bool _hasCachedCameraTransform;

	private Matrix _cachedInverseCameraTransform;

	private bool _hasCachedInverseCameraTransform;

	/// <summary>
	/// Gets or sets the viewing size of this camera's lens.
	/// </summary>
	public Vector2 LensSize
	{
		get;
		set
		{
			if (!value.Equals(in field))
			{
				field = value;
				_hasCachedCameraTransform = false;
				_hasCachedInverseCameraTransform = false;
				_events.Get<EventHandler<EventArgs>>(E_CAMERA_TRANSFORM_CHANGED)?.Invoke(this, EventArgs.Empty);
			}
		}
	} = new Vector2(2f, 2f);

	/// <summary>
	/// Gets or sets the bitwise mask used to determine what object layers are rendered by this camera.
	/// This render mask will be ANDed with the viewport's render mask to determine the actual rendered layers.
	/// </summary>
	public uint RenderMask { get; set; }

	/// <summary>
	/// Re-types the RenderMask property as a MaskFlags enum.
	/// </summary>
	public MaskFlags RenderMaskFlags
	{
		get
		{
			return (MaskFlags)RenderMask;
		}
		set
		{
			RenderMask = (uint)value;
		}
	}

	/// <summary>
	/// Gets the Matrix used to transform world coordinates to camera coordinates.
	/// </summary>
	public Matrix CameraTransform
	{
		get
		{
			UpdateCachedCameraTransform();
			return _cachedCameraTransform;
		}
	}

	/// <summary>
	/// Gets the Matrix used to transform camera coordinates to world coordinates.
	/// </summary>
	public Matrix InverseCameraTransform
	{
		get
		{
			UpdateCachedInverseCameraTransform();
			return _cachedInverseCameraTransform;
		}
	}

	/// <summary>
	/// Invoked when this camera's CameraTransform has changed.
	/// </summary>
	public event EventHandler<EventArgs>? CameraTransformChanged
	{
		add
		{
			_events.Add(E_CAMERA_TRANSFORM_CHANGED, value, (EventHandler<EventArgs>? cur, EventHandler<EventArgs> h) => (EventHandler<EventArgs>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_CAMERA_TRANSFORM_CHANGED, value, (EventHandler<EventArgs>? cur, EventHandler<EventArgs> h) => (EventHandler<EventArgs>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Creates a new camera component.
	/// </summary>
	public SceneCamera()
	{
		RenderMask = uint.MaxValue;
	}

	/// <summary>
	/// Updates the _cachedCameraTransform field if it is not currently valid.
	/// </summary>
	private void UpdateCachedCameraTransform()
	{
		if (_hasCachedCameraTransform)
		{
			return;
		}
		using (_cacheLock.EnterScope())
		{
			if (!_hasCachedCameraTransform)
			{
				if (Node != null)
				{
					_cachedCameraTransform = Matrix.Scaling(2f / LensSize) * Node.InverseWorldTransform;
				}
				else
				{
					_cachedCameraTransform = Matrix.Identity;
				}
				_hasCachedCameraTransform = true;
			}
		}
	}

	/// <summary>
	/// Updates the _cachedInverseCameraTransform field if it is not currently valid.
	/// </summary>
	private void UpdateCachedInverseCameraTransform()
	{
		if (_hasCachedInverseCameraTransform)
		{
			return;
		}
		using (_cacheLock.EnterScope())
		{
			if (!_hasCachedInverseCameraTransform)
			{
				if (Node != null)
				{
					_cachedInverseCameraTransform = Node.WorldTransform * Matrix.Scaling(LensSize / 2f);
				}
				else
				{
					_cachedInverseCameraTransform = Matrix.Identity;
				}
				_hasCachedInverseCameraTransform = true;
			}
		}
	}

	/// <summary>
	/// Called when this SceneComponent has been attached to a SceneNode.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentAttached(SceneNode node)
	{
		Node.WorldTransformChanged += OnWorldTransformChanged;
		OnWorldTransformChanged(null, null);
	}

	/// <summary>
	/// Called when this SceneComponent is about to be detached from a SceneNode.
	/// This method will be called after events are fired.
	/// </summary>
	protected override void OnComponentDetaching(SceneNode node)
	{
		Node.WorldTransformChanged -= OnWorldTransformChanged;
		OnWorldTransformChanged(null, null);
	}

	/// <summary>
	/// Called when the world transform has changed.
	/// </summary>
	private void OnWorldTransformChanged(object? sender, EventArgs? e)
	{
		_hasCachedCameraTransform = false;
		_hasCachedInverseCameraTransform = false;
		_events.Get<EventHandler<EventArgs>>(E_CAMERA_TRANSFORM_CHANGED)?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Called by SceneComponent.Clone to create a new component that is a copy of the current instance.
	/// SceneComponent.Clone will perform any remaining data-copying tasks on the newly-created component.
	/// </summary>
	/// <param name="clones">A dictionary containing all existing clones. This object will check to see if it exists in the dictionary before returning a newly-created clone.</param>
	protected override SceneComponent GetClone(IDictionary<object, object> clones)
	{
		return new SceneCamera
		{
			LensSize = LensSize,
			RenderMask = RenderMask
		};
	}
}
