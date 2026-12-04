using System;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Halfling.Scene2D;

/// <summary>
/// The base class for classes that define the area into which a scene is rendered.
/// </summary>
public class SceneViewport
{
	private IntVector2 _lastRenderSize;

	private Matrix _cachedViewportTransform;

	private RotRect _cachedCameraRect;

	private IntRect _cachedViewportRect;

	private bool _hasCachedValues;

	private Matrix _cachedInverseViewportTransform;

	private bool _hasCachedInverseViewportTransform;

	private Matrix _cachedScreenTransform;

	private bool _hasCachedScreenTransform;

	private Matrix _cachedInverseScreenTransform;

	private bool _hasCachedInverseScreenTransform;

	/// <summary>
	/// Gets or sets the region of the window onto which the scene will be rendered. If null, the entire screen will be used.
	/// </summary>
	public IntRect? Region
	{
		get;
		set
		{
			IntRect? intRect = field;
			IntRect? intRect2 = value;
			if (intRect.HasValue != intRect2.HasValue || (intRect.HasValue && intRect.GetValueOrDefault() != intRect2.GetValueOrDefault()))
			{
				field = value;
				_hasCachedValues = false;
			}
		}
	}

	/// <summary>
	/// Gets or sets the camera component that determines what is "seen" through this SceneViewport.
	/// The scene graph that will be rendered is the one in which the camera component's attached node exists.
	/// </summary>
	public SceneCamera? Camera
	{
		get;
		set
		{
			if (field != value)
			{
				if (field != null)
				{
					field.CameraTransformChanged -= OnCameraTransformChanged;
				}
				field = value;
				if (field != null)
				{
					field.CameraTransformChanged += OnCameraTransformChanged;
				}
				_hasCachedValues = false;
			}
		}
	}

	/// <summary>
	/// Gets or sets the bitwise mask used to determine what object layers are rendered by this viewport.
	/// This render mask will be ANDed with the camera's render mask to determine the actual rendered layers.
	/// </summary>
	public uint RenderMask { get; set; } = uint.MaxValue;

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
	/// Gets or sets how the camera's lens rect should be modified if its aspect ratio differs from the viewport's rect.
	/// </summary>
	public AspectMode AspectMode
	{
		get;
		set
		{
			if (field != value)
			{
				field = value;
				_hasCachedValues = false;
			}
		}
	}

	/// <summary>
	/// Gets or sets the color to which this viewport is cleared before its contents are rendered,
	/// or null to disable color buffer clearing. The default is black.
	/// </summary>
	public Color? ClearColor { get; set; } = Color.Black;

	/// <summary>
	/// Gets or sets the value to which this viewport's depth buffer is cleared before its contents are rendered,
	/// or null to disable depth buffer clearing. The default is 1.0f.
	/// </summary>
	public float? ClearDepth { get; set; } = 1f;

	/// <summary>
	/// Gets or sets the value to which this viewport's stencil buffer is cleared before its contents are rendered,
	/// or null to disable stencil buffer clearing. The default is 0.
	/// </summary>
	public byte? ClearStencil { get; set; } = 0;

	/// <summary>
	/// Gets or sets whether the camera's lens size will be forced every frame to match the pixel size of this viewport.
	/// </summary>
	public bool ForcePixelOrthographicLens { get; set; }

	/// <summary>
	/// Gets or sets the factor by which this viewport's pixel size will be scaled when ForcePixelOrthographicLens is true.
	/// </summary>
	public float PixelOrthographicFactor { get; set; } = 1f;

	/// <summary>
	/// Gets a matrix that can be used to transform world-space coordinates to viewport-space coordinates.
	/// </summary>
	public Matrix WorldToViewportTransform
	{
		get
		{
			if (Camera == null)
			{
				throw new InvalidOperationException("No camera set.");
			}
			if (Camera.RootNode == null)
			{
				throw new InvalidOperationException("Camera is not parented to scene.");
			}
			UpdateCachedValues();
			return _cachedViewportTransform;
		}
	}

	/// <summary>
	/// Gets a matrix that can be used to transform viewport-space coordinates to world-space coordinates.
	/// </summary>
	public Matrix ViewportToWorldTransform
	{
		get
		{
			if (Camera == null)
			{
				throw new InvalidOperationException("No camera set.");
			}
			if (Camera.RootNode == null)
			{
				throw new InvalidOperationException("Camera is not parented to scene.");
			}
			UpdateCachedInverseViewportTransform();
			return _cachedInverseViewportTransform;
		}
	}

	/// <summary>
	/// Gets a matrix that can be used to transform world-space coordinates to screen pixel-space coordinates.
	/// </summary>
	public Matrix WorldToScreenTransform
	{
		get
		{
			if (Camera == null)
			{
				throw new InvalidOperationException("No camera set.");
			}
			if (Camera.RootNode == null)
			{
				throw new InvalidOperationException("Camera is not parented to scene.");
			}
			UpdateCachedScreenTransform();
			return _cachedScreenTransform;
		}
	}

	/// <summary>
	/// Gets a matrix that can be used to transform screen pixel-space coordinates to world-space coordinates.
	/// </summary>
	public Matrix ScreenToWorldTransform
	{
		get
		{
			if (Camera == null)
			{
				throw new InvalidOperationException("No camera set.");
			}
			if (Camera.RootNode == null)
			{
				throw new InvalidOperationException("Camera is not parented to scene.");
			}
			UpdateCachedInverseScreenTransform();
			return _cachedInverseScreenTransform;
		}
	}

	/// <summary>
	/// Returns the effective size of the camera's lens after the AspectMode settings have been applied.
	/// </summary>
	public Vector2 EffectiveCameraLensSize
	{
		get
		{
			if (Camera == null)
			{
				throw new InvalidOperationException("Cannot get the EffectiveCameraLensSize while the Camera is null.");
			}
			UpdateCachedValues();
			IntRect viewportRect = GetBaseViewportRect();
			GetXYFactors(Camera.LensSize, viewportRect, AspectMode, out var camXFactor, out var camYFactor, out var _, out var _);
			Vector2 lensSize = Camera.LensSize;
			lensSize.X *= camXFactor;
			lensSize.Y *= camYFactor;
			return lensSize;
		}
	}

	/// <summary>
	/// Invoked immediately before the viewport is drawn to the screen.
	/// The render state will be set up for rendering world-space objects.
	/// </summary>
	public event EventHandler<DrawEventArgs>? BeforeDraw;

	/// <summary>
	/// Invoked immediately after the viewport is drawn to the screen.
	/// The render state will still be set up for rendering world-space objects.
	/// </summary>
	public event EventHandler<DrawEventArgs>? AfterDraw;

	/// <summary>
	/// Invoked immediately before the viewport handles user input.
	/// </summary>
	public event EventHandler<InputEventArgs>? BeforeInput;

	/// <summary>
	/// Invoked immediately after the viewport handles user input.
	/// </summary>
	public event EventHandler<InputEventArgs>? AfterInput;

	/// <summary>
	/// Creates a new SceneViewport.
	/// </summary>
	/// <param name="region">The region of the window onto which the scene will be rendered.</param>
	/// <param name="camera">
	/// The CameraNode that determines what is "seen" through this SceneViewport.
	/// The scene graph that will be rendered is the one in which the CameraNode exists.
	/// </param>
	public SceneViewport(IntRect? region = null, SceneCamera? camera = null)
	{
		Region = region;
		Camera = camera;
	}

	/// <summary>
	/// Handles user input, transforming screen mouse coordinates to world mouse coordinates.
	/// </summary>
	public virtual void Input()
	{
		if (Camera == null)
		{
			throw new InvalidOperationException("Cannot handle input with no camera set.");
		}
		if (Camera.RootNode == null)
		{
			throw new InvalidOperationException("Cannot handle input if the camera component's is not attached to a node in a scene.");
		}
		UpdateCameraLens();
		UpdateCachedValues();
		Vector2 worldMouseLoc = TransformScreenPointToWorld(App.Mouse.Location);
		BeforeInput?.Invoke(this, new InputEventArgs(worldMouseLoc, this, Camera.RootNode));
		Camera.RootNode.Input(worldMouseLoc, this);
		AfterInput?.Invoke(this, new InputEventArgs(worldMouseLoc, this, Camera.RootNode));
	}

	/// <summary>
	/// Draws the scene into this SceneViewport.
	/// </summary>
	public virtual void Draw()
	{
		if (Camera == null)
		{
			throw new InvalidOperationException("Cannot render with no camera set.");
		}
		if (Camera.RootNode == null)
		{
			throw new InvalidOperationException("Cannot render if the camera component's is not attached to a node in a scene.");
		}
		UpdateCameraLens();
		UpdateCachedValues();
		IntRect? oldViewport = App.Graphics.Viewport;
		App.Graphics.Viewport = _cachedViewportRect;
		IntRect? oldClipper = App.Graphics.Clipper;
		if (oldClipper.HasValue)
		{
			IntRect newClipper = oldClipper.Value;
			newClipper.Location -= _cachedViewportRect.Location;
			App.Graphics.Clipper = newClipper;
		}
		using (App.Graphics.PushTransform())
		{
			App.Graphics.Transform = _cachedViewportTransform;
			App.Graphics.Clear(ClearColor, ClearDepth, ClearStencil);
			BeforeDraw?.Invoke(this, new DrawEventArgs(this, Camera, Camera.RootNode, _cachedCameraRect));
			uint mask = RenderMask & Camera.RenderMask;
			Camera.RootNode.Draw(this, Camera, _cachedCameraRect, mask);
			AfterDraw?.Invoke(this, new DrawEventArgs(this, Camera, Camera.RootNode, _cachedCameraRect));
		}
		App.Graphics.Viewport = oldViewport;
		App.Graphics.Clipper = oldClipper;
	}

	/// <summary>
	/// If necessary, updates the size of the camera's lens.
	/// </summary>
	public void UpdateCameraLens()
	{
		if (ForcePixelOrthographicLens && Camera != null)
		{
			Camera.LensSize = (Vector2)GetBaseViewportRect().Size * PixelOrthographicFactor;
		}
	}

	/// <summary>
	/// Transforms the specified screen-space pixel coordinate to a world-space coordinate.
	/// </summary>
	public Vector2 TransformScreenPointToWorld(Vector2 screenPoint)
	{
		if (Camera == null)
		{
			throw new InvalidOperationException("Cannot convert from screen coordinates with no camera set.");
		}
		if (Camera.RootNode == null)
		{
			throw new InvalidOperationException("Cannot convert from screen coordinates if the camera component's is not attached to a node in a scene.");
		}
		UpdateCachedInverseScreenTransform();
		return _cachedInverseScreenTransform.TransformPoint(in screenPoint);
	}

	/// <summary>
	/// Transforms the specified screen-space pixel shape to a world-space shape.
	/// </summary>
	public T TransformScreenShapeToWorld<T>(T shape) where T : IShape
	{
		if (Camera == null)
		{
			throw new InvalidOperationException("Cannot convert from screen coordinates with no camera set.");
		}
		if (Camera.RootNode == null)
		{
			throw new InvalidOperationException("Cannot convert from screen coordinates if the camera component's is not attached to a node in a scene.");
		}
		UpdateCachedInverseScreenTransform();
		return _cachedInverseScreenTransform.TransformShape(in shape);
	}

	/// <summary>
	/// Transforms the specified screen-space pixel offset to a world-space offset.
	/// This method is different than TransformScreenPointToWorld in that it treats
	/// the vector as an arbitrarily-located offset instead of a fixed point in space.
	/// </summary>
	public Vector2 TransformScreenOffsetToWorld(Vector2 offset)
	{
		if (Camera == null)
		{
			throw new InvalidOperationException("Cannot convert from screen coordinates with no camera set.");
		}
		if (Camera.RootNode == null)
		{
			throw new InvalidOperationException("Cannot convert from screen coordinates if the camera component's is not attached to a node in a scene.");
		}
		UpdateCachedInverseScreenTransform();
		return _cachedInverseScreenTransform.TransformOffset(in offset);
	}

	/// <summary>
	/// Transforms the specified viewport-space coordinate to a world-space coordinate.
	/// </summary>
	public Vector2 TransformViewportPointToWorld(Vector2 viewportPoint)
	{
		if (Camera == null)
		{
			throw new InvalidOperationException("Cannot convert from viewport coordinates with no camera set.");
		}
		if (Camera.RootNode == null)
		{
			throw new InvalidOperationException("Cannot convert from viewport coordinates if the camera component's is not attached to a node in a scene.");
		}
		UpdateCachedInverseViewportTransform();
		return _cachedInverseViewportTransform.TransformPoint(in viewportPoint);
	}

	/// <summary>
	/// Transforms the specified viewport-space shape to a world-space shape.
	/// </summary>
	public T TransformViewportShapeToWorld<T>(T shape) where T : IShape
	{
		if (Camera == null)
		{
			throw new InvalidOperationException("Cannot convert from viewport coordinates with no camera set.");
		}
		if (Camera.RootNode == null)
		{
			throw new InvalidOperationException("Cannot convert from viewport coordinates if the camera component's is not attached to a node in a scene.");
		}
		UpdateCachedInverseViewportTransform();
		return _cachedInverseViewportTransform.TransformShape(in shape);
	}

	/// <summary>
	/// Transforms the specified viewport-space offset to a world-space offset.
	/// This method is different than TransformViewportPointToWorld in that it treats
	/// the vector as an arbitrarily-located offset instead of a fixed point in space.
	/// </summary>
	public Vector2 TransformViewportOffsetToWorld(Vector2 offset)
	{
		if (Camera == null)
		{
			throw new InvalidOperationException("Cannot convert from viewport coordinates with no camera set.");
		}
		if (Camera.RootNode == null)
		{
			throw new InvalidOperationException("Cannot convert from viewport coordinates if the camera component's is not attached to a node in a scene.");
		}
		UpdateCachedInverseViewportTransform();
		return _cachedInverseViewportTransform.TransformOffset(in offset);
	}

	/// <summary>
	/// Transforms the specified viewport/screen-space direction to a world-space direction.
	/// </summary>
	public Direction TransformRotationToWorld(Direction rotation)
	{
		if (Camera == null)
		{
			throw new InvalidOperationException("Cannot convert from screen/viewport coordinates with no camera set.");
		}
		if (Camera.RootNode == null)
		{
			throw new InvalidOperationException("Cannot convert from screen/viewport coordinates if the camera component's is not attached to a node in a scene.");
		}
		return Camera.Node.TransformRotationFromWorld(rotation);
	}

	/// <summary>
	/// Transforms the specified world-space coordinate to a screen-space pixel coordinate.
	/// </summary>
	public Vector2 TransformScreenPointFromWorld(Vector2 worldPoint)
	{
		if (Camera == null)
		{
			throw new InvalidOperationException("Cannot convert to screen coordinates with no camera set.");
		}
		if (Camera.RootNode == null)
		{
			throw new InvalidOperationException("Cannot convert to screen coordinates if the camera component's is not attached to a node in a scene.");
		}
		UpdateCachedScreenTransform();
		return _cachedScreenTransform.TransformPoint(in worldPoint);
	}

	/// <summary>
	/// Transforms the specified world-space shape to a screen-space pixel shape.
	/// </summary>
	public T TransformScreenShapeFromWorld<T>(T shape) where T : IShape
	{
		if (Camera == null)
		{
			throw new InvalidOperationException("Cannot convert to screen coordinates with no camera set.");
		}
		if (Camera.RootNode == null)
		{
			throw new InvalidOperationException("Cannot convert to screen coordinates if the camera component's is not attached to a node in a scene.");
		}
		UpdateCachedScreenTransform();
		return _cachedScreenTransform.TransformShape(in shape);
	}

	/// <summary>
	/// Transforms the specified world-space offset to a screen-space pixel offset.
	/// This method is different than TransformScreenPointFromWorld in that it treats
	/// the vector as an arbitrarily-located offset instead of a fixed point in space.
	/// </summary>
	public Vector2 TransformScreenOffsetFromWorld(Vector2 offset)
	{
		if (Camera == null)
		{
			throw new InvalidOperationException("Cannot convert to screen coordinates with no camera set.");
		}
		if (Camera.RootNode == null)
		{
			throw new InvalidOperationException("Cannot convert to screen coordinates if the camera component's is not attached to a node in a scene.");
		}
		UpdateCachedScreenTransform();
		return _cachedScreenTransform.TransformOffset(in offset);
	}

	/// <summary>
	/// Transforms the specified world-space coordinate to a viewport-space coordinate.
	/// </summary>
	public Vector2 TransformViewportPointFromWorld(Vector2 worldPoint)
	{
		if (Camera == null)
		{
			throw new InvalidOperationException("Cannot convert to viewport coordinates with no camera set.");
		}
		if (Camera.RootNode == null)
		{
			throw new InvalidOperationException("Cannot convert to viewport coordinates if the camera component's is not attached to a node in a scene.");
		}
		UpdateCachedValues();
		return _cachedViewportTransform.TransformPoint(in worldPoint);
	}

	/// <summary>
	/// Transforms the specified world-space shape to a viewport-space shape.
	/// </summary>
	public T TransformViewportShapeFromWorld<T>(T shape) where T : IShape
	{
		if (Camera == null)
		{
			throw new InvalidOperationException("Cannot convert to viewport coordinates with no camera set.");
		}
		if (Camera.RootNode == null)
		{
			throw new InvalidOperationException("Cannot convert to viewport coordinates if the camera component's is not attached to a node in a scene.");
		}
		UpdateCachedValues();
		return _cachedViewportTransform.TransformShape(in shape);
	}

	/// <summary>
	/// Transforms the specified world-space offset to a viewport-space offset.
	/// This method is different than TransformViewportPointFromWorld in that it treats
	/// the vector as an arbitrarily-located offset instead of a fixed point in space.
	/// </summary>
	public Vector2 TransformViewportOffsetFromWorld(Vector2 offset)
	{
		if (Camera == null)
		{
			throw new InvalidOperationException("Cannot convert to viewport coordinates with no camera set.");
		}
		if (Camera.RootNode == null)
		{
			throw new InvalidOperationException("Cannot convert to viewport coordinates if the camera component's is not attached to a node in a scene.");
		}
		UpdateCachedValues();
		return _cachedViewportTransform.TransformOffset(in offset);
	}

	/// <summary>
	/// Transforms the specified world-space rotation to a viewport/screen-space rotation.
	/// </summary>
	public Direction TransformRotationFromWorld(Direction rotation)
	{
		if (Camera == null)
		{
			throw new InvalidOperationException("Cannot convert to viewport/screen coordinates with no camera set.");
		}
		if (Camera.RootNode == null)
		{
			throw new InvalidOperationException("Cannot convert to viewport/screen coordinates if the camera component's is not attached to a node in a scene.");
		}
		return Camera.Node.TransformRotationToWorld(rotation);
	}

	/// <summary>
	/// Returns the world-relative viewing rect of the camera.
	/// </summary>
	public RotRect GetWorldViewRect()
	{
		if (Camera == null)
		{
			throw new InvalidOperationException("Cannot get world view rect with no camera set.");
		}
		if (Camera.RootNode == null)
		{
			throw new InvalidOperationException("Cannot get world view rect if the camera component's is not attached to a node in a scene.");
		}
		UpdateCachedValues();
		IntRect viewportRect = GetBaseViewportRect();
		GetXYFactors(Camera.LensSize, viewportRect, AspectMode, out var camXFactor, out var camYFactor, out var _, out var _);
		return GetCameraRect(camXFactor, camYFactor);
	}

	/// <summary>
	/// Returns the screen-pixel-relative rectangle of the viewport, which depending on the AspectMode may be
	/// smaller than the specified Region.
	/// </summary>
	public IntRect GetViewportRect()
	{
		if (Camera == null)
		{
			throw new InvalidOperationException("Cannot get viewport rect with no camera set.");
		}
		if (Camera.RootNode == null)
		{
			throw new InvalidOperationException("Cannot get viewport rect if the camera component's is not attached to a node in a scene.");
		}
		UpdateCachedValues();
		IntRect viewportRect = GetBaseViewportRect();
		GetXYFactors(Camera.LensSize, viewportRect, AspectMode, out var _, out var _, out var viewportXFactor, out var viewportYFactor);
		return viewportRect.Inflate((int)((float)viewportRect.Width * (viewportXFactor - 1f) * 0.5f), (int)((float)viewportRect.Height * (viewportYFactor - 1f) * 0.5f));
	}

	/// <summary>
	/// Gets the viewport rect based on the specified Region or current screen size before being modified to correct the aspect ratio.
	/// </summary>
	private IntRect GetBaseViewportRect()
	{
		return Region ?? new IntRect(in IntVector2.Zero, App.Graphics.CurrentRenderSize);
	}

	/// <summary>
	/// Gets the current camera lens rect before being modified to correct the aspect ratio.
	/// </summary>
	private RotRect GetCameraRect(float camXFactor, float camYFactor)
	{
		Matrix invCam = Camera.InverseCameraTransform;
		Vector2 topLeft = invCam.TransformPoint(new Vector2(-1f * camXFactor, -1f * camYFactor));
		Vector2 topRight = invCam.TransformPoint(new Vector2(1f * camXFactor, -1f * camYFactor));
		Vector2 bottomLeft = invCam.TransformPoint(new Vector2(-1f * camXFactor, 1f * camYFactor));
		float width = topLeft.DistanceTo(in topRight);
		float height = topLeft.DistanceTo(in bottomLeft);
		Direction rot = topLeft.DirectionTo(in topRight);
		return new RotRect(topLeft.X, topLeft.Y, width, height, rot);
	}

	/// <summary>
	/// Outputs the X and Y factors to adjust the camera rect depending on the specified aspect mode.
	/// </summary>
	private static void GetXYFactors(Vector2 camLensSize, Rect viewportRect, AspectMode mode, out float camXFactor, out float camYFactor, out float viewportXFactor, out float viewportYFactor)
	{
		float viewportXYRatio = viewportRect.Width / viewportRect.Height;
		float camXYRatio = camLensSize.X / camLensSize.Y;
		float ratioRatio = camXYRatio / viewportXYRatio;
		switch (mode)
		{
		case AspectMode.Stretch:
			viewportXFactor = 1f;
			viewportYFactor = 1f;
			camXFactor = 1f;
			camYFactor = 1f;
			break;
		case AspectMode.Crop:
			viewportXFactor = 1f;
			viewportYFactor = 1f;
			if (ratioRatio > 1f)
			{
				camXFactor = 1f / ratioRatio;
				camYFactor = 1f;
			}
			else
			{
				camXFactor = 1f;
				camYFactor = ratioRatio;
			}
			break;
		case AspectMode.Enlarge:
			viewportXFactor = 1f;
			viewportYFactor = 1f;
			if (ratioRatio > 1f)
			{
				camXFactor = 1f;
				camYFactor = ratioRatio;
			}
			else
			{
				camXFactor = 1f / ratioRatio;
				camYFactor = 1f;
			}
			break;
		case AspectMode.AdjustX:
			viewportXFactor = 1f;
			viewportYFactor = 1f;
			camXFactor = 1f / ratioRatio;
			camYFactor = 1f;
			break;
		case AspectMode.AdjustY:
			viewportXFactor = 1f;
			viewportYFactor = 1f;
			camXFactor = 1f;
			camYFactor = ratioRatio;
			break;
		case AspectMode.Letterbox:
			if (ratioRatio > 1f)
			{
				viewportXFactor = 1f;
				viewportYFactor = 1f / ratioRatio;
			}
			else
			{
				viewportXFactor = ratioRatio;
				viewportYFactor = 1f;
			}
			camXFactor = 1f;
			camYFactor = 1f;
			break;
		default:
			throw new NotSupportedException($"AspectMode '{mode}' is not supported.");
		}
	}

	/// <summary>
	/// If necessary, updates the cached values.
	/// </summary>
	private void UpdateCachedValues()
	{
		if (App.Graphics.CurrentRenderSize != _lastRenderSize)
		{
			_hasCachedValues = false;
			_lastRenderSize = App.Graphics.CurrentRenderSize;
		}
		if (!_hasCachedValues)
		{
			_cachedViewportRect = GetBaseViewportRect();
			GetXYFactors(Camera.LensSize, _cachedViewportRect, AspectMode, out var camXFactor, out var camYFactor, out var viewportXFactor, out var viewportYFactor);
			_cachedCameraRect = GetCameraRect(camXFactor, camYFactor);
			_cachedViewportRect = _cachedViewportRect.Inflate((int)((float)_cachedViewportRect.Width * (viewportXFactor - 1f) * 0.5f), (int)((float)_cachedViewportRect.Height * (viewportYFactor - 1f) * 0.5f));
			_cachedViewportTransform = Matrix.Scaling(1f / camXFactor, -1f / camYFactor) * Camera.CameraTransform;
			_hasCachedValues = true;
			_hasCachedInverseViewportTransform = false;
			_hasCachedScreenTransform = false;
			_hasCachedInverseScreenTransform = false;
		}
	}

	/// <summary>
	/// If necessary, updates the _cachedInverseViewportTransform field.
	/// </summary>
	private void UpdateCachedInverseViewportTransform()
	{
		UpdateCachedValues();
		if (!_hasCachedInverseViewportTransform)
		{
			GetXYFactors(Camera.LensSize, _cachedViewportRect, AspectMode, out var camXFactor, out var camYFactor, out var _, out var _);
			_cachedInverseViewportTransform = Camera.InverseCameraTransform * Matrix.Scaling(camXFactor, 0f - camYFactor);
			_hasCachedInverseViewportTransform = true;
		}
	}

	/// <summary>
	/// If necessary, updates the _cachedScreenTransform field.
	/// </summary>
	private void UpdateCachedScreenTransform()
	{
		UpdateCachedValues();
		if (!_hasCachedScreenTransform)
		{
			IntRect viewportRect = GetViewportRect();
			_cachedScreenTransform = Matrix.Translation(viewportRect.X, viewportRect.Y) * Matrix.Scaling((float)viewportRect.Width / 2f, (float)viewportRect.Height / 2f) * Matrix.Translation(1f, 1f) * Matrix.YFlip * _cachedViewportTransform;
			_hasCachedScreenTransform = true;
			_hasCachedInverseScreenTransform = false;
		}
	}

	/// <summary>
	/// If necessary, updates the _cachedInverseScreenTransform field.
	/// </summary>
	private void UpdateCachedInverseScreenTransform()
	{
		UpdateCachedInverseViewportTransform();
		if (!_hasCachedInverseScreenTransform)
		{
			IntRect viewportRect = GetViewportRect();
			_cachedInverseScreenTransform = _cachedInverseViewportTransform * Matrix.YFlip * Matrix.Translation(-1f, -1f) * Matrix.Scaling(2f / (float)viewportRect.Width, 2f / (float)viewportRect.Height) * Matrix.Translation(-viewportRect.X, -viewportRect.Y);
			_hasCachedInverseScreenTransform = true;
		}
	}

	/// <summary>
	/// Called when the camera's lens transform has changed.
	/// </summary>
	private void OnCameraTransformChanged(object? sender, EventArgs e)
	{
		_hasCachedValues = false;
	}
}
