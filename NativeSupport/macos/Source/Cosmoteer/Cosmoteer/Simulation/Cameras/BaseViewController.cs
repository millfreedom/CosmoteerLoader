using System;
using System.Collections.Generic;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Audio;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Logging;
using Halfling.Pooling;
using Halfling.Scene2D;

namespace Cosmoteer.Simulation.Cameras;

/// <summary>
/// The base class for classes that allow the player to control the game camera.
/// </summary>
internal class BaseViewController : SceneComponent, IDisposable
{
	protected readonly IViewControllerScene _scene;

	private Vector2 _frLocation;

	private Direction _frRotation;

	private float _frZoomScale = 1f;

	private bool _frameOfReferenceWasSignificant;

	private bool _frameOfRotationWasSignificant;

	private readonly Dictionary<IFocusTarget, bool> _focusTargets = new Dictionary<IFocusTarget, bool>();

	private bool _cancelOnArrival;

	private SoundInstance? _zoomSoundInstance;

	private float? _prevZoomForZoomSound;

	private bool _isSettingNodeTransform;

	/// <summary>
	/// Gets the camera rules.
	/// </summary>
	public CameraRules Rules { get; }

	/// <summary>
	/// Gets the current frame of reference used by this view controller,
	/// or null if the frame of reference is the world root.
	/// As the frame of reference moves, this view controller will move along with it.
	/// </summary>
	public IFrameOfReference? FrameOfReference { get; private set; }

	/// <summary>
	/// Gets or sets the location of this view controller relative to its current
	/// frame of reference, or relative to the world root if no frame of reference
	/// is currently set.
	/// </summary>
	public Vector2 FRLocation
	{
		get
		{
			return _frLocation;
		}
		set
		{
			value = ClampFRLocation(value);
			if (!value.Equals(in _frLocation))
			{
				_frLocation = value;
				_isSettingNodeTransform = true;
				if (FrameOfReference != null)
				{
					Node.WorldLocation = FrameOfReference.TransformPointToWorld(_frLocation);
				}
				else
				{
					Node.WorldLocation = _frLocation;
				}
				_isSettingNodeTransform = false;
			}
		}
	}

	/// <summary>
	/// Gets the selection rect frame of reference location of this view controller.
	/// </summary>
	public Vector2 SelectionRectFRLocation
	{
		get
		{
			Vector2 frLoc = FRLocation;
			if (FrameOfReference?.SelectionRectFrameOfReference != null)
			{
				Vector2 worldLoc = FrameOfReference.TransformPointToWorld(frLoc);
				return FrameOfReference.SelectionRectFrameOfReference.TransformPointFromWorld(worldLoc);
			}
			return frLoc;
		}
	}

	/// <summary>
	/// Gets the rotation of the current FrameOfReference, or zero if there is no frame of reference.
	/// </summary>
	public Direction FrameOfReferenceRotation => FrameOfReference?.Rotation ?? Direction.Zero;

	/// <summary>
	/// Gets the current frame of rotation used by this view controller,
	/// or null if the frame of rotation is the world root.
	/// As the frame of rotation rotates, this view controller will rotate along with it.
	/// </summary>
	public IFrameOfRotation? FrameOfRotation { get; private set; }

	/// <summary>
	/// Gets or sets the rotation of this view controller relative to its current
	/// frame of rotation, or relative to the world root if no frame of rotation
	/// is currently set.
	/// </summary>
	public Direction FRRotation
	{
		get
		{
			return _frRotation;
		}
		set
		{
			if (!value.Equals(_frRotation))
			{
				_frRotation = value;
				_isSettingNodeTransform = true;
				if (FrameOfRotation != null)
				{
					Node.WorldRotation = FrameOfRotation.WorldRotation + (float)_frRotation;
				}
				else
				{
					Node.WorldRotation = _frRotation;
				}
				_isSettingNodeTransform = false;
			}
		}
	}

	/// <summary>
	/// Gets or sets the target rotation relative to the current frame of rotation
	/// towards which this view controller will rotate.
	/// </summary>
	public Direction FRTargetRotation { get; set; }

	/// <summary>
	/// Gets or sets the zoom scale of this view controller relative to its current
	/// frame of reference, or relative to the world root if no frame of reference is currently set.
	/// </summary>
	public float FRZoomScale
	{
		get
		{
			return _frZoomScale;
		}
		set
		{
			if (float.IsNaN(value))
			{
				throw new ArgumentException("Setting FRZoomScale to NaN.");
			}
			if (!value.Equals(_frZoomScale))
			{
				_frZoomScale = value;
				_isSettingNodeTransform = true;
				if (FrameOfReference != null)
				{
					Node.WorldUniformScale = FrameOfReference.TransformScaleToWorld(_frZoomScale);
				}
				else
				{
					Node.WorldUniformScale = _frZoomScale;
				}
				_isSettingNodeTransform = false;
			}
		}
	}

	/// <summary>
	/// Gets or sets the target zoom level that this view controller will smoothly move to.
	/// </summary>
	public float FRTargetZoomScale
	{
		get;
		set
		{
			if (float.IsNaN(value))
			{
				throw new ArgumentException("Setting FRZoomScale to NaN.");
			}
			field = value;
		}
	} = 1f;

	/// <summary>
	/// Gets the minimum frame-relative zoom scale.
	/// </summary>
	public float FRMinZoomScale => TransformWorldScaleToFrame(Rules.MinScale);

	/// <summary>
	/// Gets the maximum frame-relative zoom scale.
	/// </summary>
	public float FRMaxZoomScale => TransformWorldScaleToFrame(Rules.MaxScale);

	/// <summary>
	/// Gets the frame-relative location of the mouse cursor.
	/// </summary>
	public Vector2 FRMouseLoc => TransformWorldPointToFrame(_scene.WorldMouseLoc);

	/// <summary>
	/// Gets the targets that are currently focused.
	/// </summary>
	public Dictionary<IFocusTarget, bool>.KeyCollection FocusTargets => _focusTargets.Keys;

	/// <summary>
	/// Called when any focus targets have been added or removed.
	/// </summary>
	public event EventHandler<EventArgs>? FocusChanged;

	/// <summary>
	/// Invoked when the frame of reference has been changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<IFrameOfReference?>>? FrameOfReferenceChanged;

	/// <summary>
	/// Invoked when the frame of rotation has been changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<IFrameOfRotation?>>? FrameOfRotationChanged;

	/// <summary>
	/// Creates a new BaseViewController.
	/// </summary>
	public BaseViewController(IViewControllerScene scene, CameraRules rules)
	{
		if (scene == null)
		{
			throw new ArgumentNullException("scene");
		}
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		_scene = scene;
		Rules = rules;
		UpdateBucket = 1;
	}

	/// <summary>
	/// Releases any unmanaged resources controlled by this ViewController.
	/// </summary>
	public virtual void Dispose()
	{
		_zoomSoundInstance?.Stop();
		_zoomSoundInstance = null;
	}

	/// <summary>
	/// Sets the current frame of reference to the specified object.
	/// As the frame of reference moves, this view controller will move along with it.
	/// Set to null to revert to using the world root as the frame of reference.
	/// </summary>
	/// <param name="keepWorldLocation">
	/// If true, the world location of this view controller will remain unchanged and the frame-relative location will be updated.
	/// If false, the frame-relative location of this view controller will remain unchanged and the world location will be updated.
	/// </param>
	public void SetFrameOfReference(IFrameOfReference? frameOfReference, bool keepWorldLocation = true)
	{
		if (frameOfReference == FrameOfReference)
		{
			return;
		}
		float curWorldTargetZoomScale = TransformFrameScaleToWorld(FRTargetZoomScale);
		if (FrameOfReference != null)
		{
			FrameOfReference.WorldTransformChanged -= OnFrameWorldTransformChanged;
			if (FrameOfReference is Ship ship)
			{
				ship.StructureContiguity.ShipSplit -= OnFrameOfReferenceShipSplit;
			}
		}
		IFrameOfReference oldFrameOfReference = FrameOfReference;
		FrameOfReference = frameOfReference;
		if (FrameOfReference != null)
		{
			_frameOfReferenceWasSignificant = FrameOfReference.IsSignificant;
			FrameOfReference.WorldTransformChanged += OnFrameWorldTransformChanged;
			if (FrameOfReference is Ship ship2)
			{
				ship2.StructureContiguity.ShipSplit += OnFrameOfReferenceShipSplit;
			}
		}
		if (keepWorldLocation)
		{
			_frLocation = TransformWorldPointToFrame(Node.WorldLocation);
			_frZoomScale = TransformWorldScaleToFrame(Node.WorldUniformScale);
			FRTargetZoomScale = TransformWorldScaleToFrame(curWorldTargetZoomScale);
		}
		else
		{
			_isSettingNodeTransform = true;
			Node.WorldLocation = TransformFramePointToWorld(_frLocation);
			Node.WorldUniformScale = TransformFrameScaleToWorld(_frZoomScale);
			_isSettingNodeTransform = false;
		}
		FrameOfReferenceChanged?.Invoke(this, new ValueChangedEventArgs<IFrameOfReference>(oldFrameOfReference, FrameOfReference));
	}

	/// <summary>
	/// Sets the current frame of rotation to the specified object.
	/// As the frame of rotation rotates, this view controller will rotate along with it.
	/// Set to null to revert to using the world root as the frame of rotation.
	/// </summary>
	/// <param name="keepWorldRotation">
	/// If true, the world rotation of this view controller will remain unchanged and the frame-relative rotation will be updated.
	/// If false, the frame
	/// </param>
	public void SetFrameOfRotation(IFrameOfRotation? frameOfRotation, bool keepWorldRotation = true, bool resetTargetRotation = false)
	{
		if (frameOfRotation == FrameOfRotation)
		{
			return;
		}
		Direction targetWorldRot = TransformFrameDirectionToWorld(FRTargetRotation);
		if (FrameOfRotation != null)
		{
			FrameOfRotation.WorldRotationChanged -= OnFrameWorldRotationChanged;
			if (FrameOfRotation is Ship ship)
			{
				ship.StructureContiguity.ShipSplit -= OnFrameOfRotationShipSplit;
			}
		}
		IFrameOfRotation oldFrameOfRotation = FrameOfRotation;
		FrameOfRotation = frameOfRotation;
		if (FrameOfRotation != null)
		{
			_frameOfRotationWasSignificant = FrameOfRotation.IsSignificant;
			FrameOfRotation.WorldRotationChanged += OnFrameWorldRotationChanged;
			if (FrameOfRotation is Ship ship2)
			{
				ship2.StructureContiguity.ShipSplit += OnFrameOfRotationShipSplit;
			}
		}
		if (keepWorldRotation)
		{
			_frRotation = TransformWorldDirectionToFrame(Node.WorldRotation);
			FRTargetRotation = (resetTargetRotation ? Direction.Zero : TransformWorldDirectionToFrame(targetWorldRot));
		}
		else
		{
			_isSettingNodeTransform = true;
			Node.WorldRotation = TransformFrameDirectionToWorld(_frRotation);
			_isSettingNodeTransform = false;
			if (resetTargetRotation)
			{
				FRTargetRotation = Direction.Zero;
			}
		}
		FrameOfRotationChanged?.Invoke(this, new ValueChangedEventArgs<IFrameOfRotation>(oldFrameOfRotation, FrameOfRotation));
	}

	/// <summary>
	/// Focuses the camera on and tracks the specified objects.
	/// </summary>
	/// <param name="append">
	/// If false, the existing focus targets will be removed and replaced with the specified targets.
	/// If true, the specified targets will be added to the existing targets.
	/// </param>
	/// <param name="playSound">If true, plays a sound effect.</param>
	/// <param name="clearFrameOfReference">If true, the current FrameOfReference will be cleared.</param>
	/// <param name="clearFrameOfRotation">If true, the current FrameOfRotation will be cleared.</param>
	public void FocusOn(IEnumerable<IFocusTarget> targets, bool append = false, bool playSound = false, bool clearFrameOfReference = false, bool clearFrameOfRotation = false)
	{
		if (targets == null)
		{
			throw new ArgumentNullException("targets");
		}
		if (!append)
		{
			ClearFocus();
		}
		foreach (IFocusTarget target in targets)
		{
			if (!_focusTargets.ContainsKey(target) && target.ExistsInScene(RootNode))
			{
				_focusTargets.Add(target, target.IsSignificant);
				if (target is Ship ship)
				{
					ship.StructureContiguity.ShipSplit += OnFocusedShipSplit;
				}
			}
		}
		if (clearFrameOfReference)
		{
			SetFrameOfReference(null);
		}
		if (clearFrameOfRotation)
		{
			SetFrameOfRotation(null);
		}
		if (playSound)
		{
			App.Audio.Play(GameApp.Rules.Simulation.SimGui.ShipFocusSound, AudioGroups.Interface);
		}
		_cancelOnArrival = false;
		FocusChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Focuses the camera on the specified object.
	/// </summary>
	/// <param name="append">
	/// If false, the existing focus targets will be removed and replaced with the specified target.
	/// If true, the specified target will be added to the existing targets.
	/// </param>
	/// <param name="playSound">If true, plays a sound effect.</param>
	/// <param name="cancelOnArrival">If true, focus on the specified target will be canceled once the view has reached the target.</param>
	/// <param name="setFrameOfReference">
	/// If true, the current FrameOfReference will be set to the target.
	/// If the target can't be cast to an IFrameOfReference, then this will crash.
	/// </param>
	/// <param name="setFrameOfRotation">
	/// If true, the current FrameOfRotation will be set to the target.
	/// If the target can't be cast to an IFrameOfRotation, then this will crash.
	/// </param>
	/// <param name="zeroFRRotation">If true, the current frame-relative rotation will be zeroed relative to the target. Only has an effect if setFrameOfRotation</param>
	/// <param name="clearFrameOfReference">If true, the current FrameOfReference will be cleared.</param>
	/// <param name="clearFrameOfRotation">If true, the current FrameOfRotation will be cleared.</param>
	public void FocusOn(IFocusTarget target, bool append = false, bool playSound = false, bool cancelOnArrival = false, bool setFrameOfReference = false, bool setFrameOfRotation = false, bool zeroFRRotation = false, bool clearFrameOfReference = false, bool clearFrameOfRotation = false)
	{
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		if (!target.ExistsInScene(RootNode))
		{
			return;
		}
		if (!append)
		{
			ClearFocus();
		}
		if (!_focusTargets.ContainsKey(target))
		{
			_focusTargets.Add(target, target.IsSignificant);
			if (target is Ship ship)
			{
				ship.StructureContiguity.ShipSplit += OnFocusedShipSplit;
			}
		}
		if (setFrameOfReference)
		{
			IFrameOfReference frameOfReference = (IFrameOfReference)target;
			SetFrameOfReference(frameOfReference);
		}
		else if (clearFrameOfReference)
		{
			SetFrameOfReference(null);
		}
		if (setFrameOfRotation)
		{
			IFrameOfRotation frameOfRotation = (IFrameOfRotation)target;
			SetFrameOfRotation(frameOfRotation, keepWorldRotation: true, resetTargetRotation: true);
			if (zeroFRRotation)
			{
				FRTargetRotation = frameOfRotation.FRZeroRotation;
			}
		}
		else if (clearFrameOfRotation)
		{
			SetFrameOfRotation(null);
		}
		if (playSound)
		{
			App.Audio.Play(GameApp.Rules.Simulation.SimGui.ShipFocusSound, AudioGroups.Interface);
		}
		_cancelOnArrival = cancelOnArrival;
		FocusChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Stops tracking any currently-focused targets.
	/// </summary>
	public void ClearFocus(bool clearFramesOfReferenceAndRotation = false)
	{
		if (_focusTargets.Count > 0)
		{
			foreach (IFocusTarget target in _focusTargets.Keys)
			{
				if (target is Ship ship)
				{
					ship.StructureContiguity.ShipSplit -= OnFocusedShipSplit;
				}
			}
			_focusTargets.Clear();
			_cancelOnArrival = false;
			FocusChanged?.Invoke(this, EventArgs.Empty);
		}
		if (clearFramesOfReferenceAndRotation)
		{
			SetFrameOfReference(null);
			SetFrameOfRotation(null);
		}
	}

	/// <summary>
	/// Returns whether the view is currently focused on the specified target.
	/// </summary>
	/// <param name="only">
	/// If false, this method will return true even if there are other view targets also focused.
	/// If true, this method will return true only if the specified target is the only target.
	/// </param>
	public bool IsFocusedOn(IFocusTarget target, bool only)
	{
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		if (only)
		{
			if (_focusTargets.Count == 1)
			{
				return _focusTargets.Keys.Contains(target);
			}
			return false;
		}
		return _focusTargets.Keys.Contains(target);
	}

	/// <summary>
	/// Returns whether the view is currently focused on the specified ship or its parts.
	/// </summary>
	/// <param name="only">
	/// If false, this method will return true even if there are other view targets also focused.
	/// If true, this method will return true only if the specified target is the only target.
	/// </param>
	public bool IsFocusedOnShipOrParts(Ship ship, bool only)
	{
		if (_focusTargets.Count == 0)
		{
			return false;
		}
		if (only)
		{
			foreach (IFocusTarget target in _focusTargets.Keys)
			{
				if (target != ship && (!(target is Part part) || part.Ship != ship))
				{
					return false;
				}
			}
			return true;
		}
		foreach (IFocusTarget target2 in _focusTargets.Keys)
		{
			if (target2 == ship || (target2 is Part part2 && part2.Ship == ship))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether the view is currently focused on all of the specified targets.
	/// </summary>
	/// <param name="only">
	/// If false, this method will return true even if there are other view targets also focused.
	/// If true, this method will return true only if the specified targets are the only target.
	/// </param>
	public bool IsFocusedOn(IReadOnlyCollection<IFocusTarget> targets, bool only)
	{
		if (targets == null)
		{
			throw new ArgumentNullException("targets");
		}
		if (only && _focusTargets.Count != targets.Count)
		{
			return false;
		}
		foreach (IFocusTarget target in targets)
		{
			if (!_focusTargets.ContainsKey(target))
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Transforms a world-relative point to a frame-relative point.
	/// </summary>
	public Vector2 TransformWorldPointToFrame(Vector2 point)
	{
		if (FrameOfReference != null)
		{
			return FrameOfReference.TransformPointFromWorld(point);
		}
		return point;
	}

	/// <summary>
	/// Transforms a frame-relative point to a world-relative point.
	/// </summary>
	public Vector2 TransformFramePointToWorld(Vector2 point)
	{
		if (FrameOfReference != null)
		{
			return FrameOfReference.TransformPointToWorld(point);
		}
		return point;
	}

	/// <summary>
	/// Transforms a world-relative offset to a frame-relative offset.
	/// </summary>
	public Vector2 TransformWorldOffsetToFrame(Vector2 offset)
	{
		if (FrameOfReference != null)
		{
			return FrameOfReference.TransformOffsetFromWorld(offset);
		}
		return offset;
	}

	/// <summary>
	/// Transforms a frame-relative offset to a world-relative offset.
	/// </summary>
	public Vector2 TransformFrameOffsetToWorld(Vector2 offset)
	{
		if (FrameOfReference != null)
		{
			return FrameOfReference.TransformOffsetToWorld(offset);
		}
		return offset;
	}

	/// <summary>
	/// Transforms the specified shape from world-relative coordinates to frame-relative coordinates.
	/// </summary>
	public T TransformWorldShapeToFrame<T>(T shape) where T : IShape
	{
		if (FrameOfReference != null)
		{
			return FrameOfReference.TransformShapeFromWorld(shape);
		}
		return shape;
	}

	/// <summary>
	/// Transforms the specified shape from frame-relative coordinates to world-relative coordinates.
	/// </summary>
	public T TransformFrameShapeToWorld<T>(T shape) where T : IShape
	{
		if (FrameOfReference != null)
		{
			return FrameOfReference.TransformShapeToWorld(shape);
		}
		return shape;
	}

	/// <summary>
	/// Transforms a world-relative direction to a frame-relative direction.
	/// </summary>
	public Direction TransformWorldDirectionToFrame(Direction d)
	{
		if (FrameOfRotation != null)
		{
			return d - (float)FrameOfRotation.WorldRotation;
		}
		return d;
	}

	/// <summary>
	/// Transforms a frame-relative direction to a world-relative direction.
	/// </summary>
	public Direction TransformFrameDirectionToWorld(Direction d)
	{
		if (FrameOfRotation != null)
		{
			return FrameOfRotation.WorldRotation + (float)d;
		}
		return d;
	}

	/// <summary>
	/// Transforms a world-relative scale to a frame-relative scale.
	/// </summary>
	public float TransformWorldScaleToFrame(float zoomScale)
	{
		if (FrameOfReference != null)
		{
			return FrameOfReference.TransformScaleFromWorld(zoomScale);
		}
		return zoomScale;
	}

	/// <summary>
	/// Transforms a frame-relative scale to a world-relative scale.
	/// </summary>
	public float TransformFrameScaleToWorld(float zoomScale)
	{
		if (FrameOfReference != null)
		{
			return FrameOfReference.TransformScaleToWorld(zoomScale);
		}
		return zoomScale;
	}

	/// <summary>
	/// Updates the volume and speed of the zoom sound effect.
	/// </summary>
	public void UpdateZoomSound()
	{
		if (_zoomSoundInstance == null || _zoomSoundInstance.IsStopped)
		{
			return;
		}
		if (App.Director.PeekState() == _scene.Game)
		{
			float curZoom = FRZoomScale;
			float zoomDelta = Mathx.Sqrt(Mathx.Abs(curZoom - (_prevZoomForZoomSound ?? curZoom)));
			_zoomSoundInstance.Speed = Rules.ZoomClickSound.SpeedRange.Max * Mathx.Pow(curZoom, 0.1f);
			try
			{
				_zoomSoundInstance.Volume = _scene.ZoomSoundVolume * Mathx.Clamp01(Rules.ZoomClickSound.VolumeRange.Max * (zoomDelta / App.Clock.DeltaTime / Rules.MouseWheelZoomSpeed.Squared()) / _zoomSoundInstance.Speed);
			}
			catch
			{
				Logger.Log($"_scene.ZoomSoundVolume: {_scene.ZoomSoundVolume}");
				Logger.Log($"zoomDelta: {zoomDelta}");
				Logger.Log($"curZoom: {curZoom}");
				Logger.Log($"_prevZoomForZoomSound: {_prevZoomForZoomSound}");
				Logger.Log($"DeltaTime: {App.Clock.DeltaTime}");
				Logger.Log($"Speed: {_zoomSoundInstance.Speed}");
				throw;
			}
		}
		else
		{
			_zoomSoundInstance.Speed = 0f;
			_zoomSoundInstance.Volume = 0f;
		}
		_prevZoomForZoomSound = FRZoomScale;
	}

	/// <summary>
	/// Zooms out the target zoom to fit a box area. Will never zoom in.
	/// </summary>
	/// <param name="instant">
	/// If true, the zoom will be instantly snapped to fit the specified size.
	/// If false, the zoom will smoothly transition to fit the specified size.
	/// </param>
	/// <returns>True if actually zoomed out.</returns>
	public bool ZoomOutToFit(Vector2 size, bool instant = false)
	{
		float newFRScale = GetZoomToFitFRScale(size);
		if (newFRScale > FRTargetZoomScale)
		{
			FRTargetZoomScale = Mathx.Clamp(newFRScale, FRMinZoomScale, FRMaxZoomScale);
			if (instant)
			{
				FRZoomScale = FRTargetZoomScale;
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Zooms in the target zoom to fit a box area. Will never zoom out.
	/// </summary>
	/// <param name="instant">
	/// If true, the zoom will be instantly snapped to fit the specified size.
	/// If false, the zoom will smoothly transition to fit the specified size.
	/// </param>
	/// <returns>True if actually zoomed in.</returns>
	public bool ZoomInToFit(Vector2 size, bool instant = false)
	{
		float newFRScale = GetZoomToFitFRScale(size);
		if (newFRScale < FRTargetZoomScale)
		{
			FRTargetZoomScale = Mathx.Clamp(newFRScale, FRMinZoomScale, FRMaxZoomScale);
			if (instant)
			{
				FRZoomScale = FRTargetZoomScale;
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Zooms in or out the target zoom to fit a box area.
	/// </summary>
	/// <param name="instant">
	/// If true, the zoom will be instantly snapped to fit the specified size.
	/// If false, the zoom will smoothly transition to fit the specified size.
	/// </param>
	public void ZoomToFit(Vector2 size, bool instant = false)
	{
		float newFRScale = GetZoomToFitFRScale(size);
		FRTargetZoomScale = Mathx.Clamp(newFRScale, FRMinZoomScale, FRMaxZoomScale);
		if (instant)
		{
			FRZoomScale = FRTargetZoomScale;
		}
	}

	/// <summary>
	/// Returns (but does not actually set) the FRZoomScale to use that will perfectly frame the specified object size.
	/// </summary>
	public float GetZoomToFitFRScale(float diameter)
	{
		return GetZoomToFitFRScale(new Vector2(diameter));
	}

	/// <summary>
	/// Returns (but does not actually set) the FRZoomScale to use that will perfectly frame the specified object size.
	/// </summary>
	public float GetZoomToFitFRScale(Vector2 size)
	{
		RotRect worldViewRect = _scene.Game?.Gui.GetWorldViewRect(_scene.Viewport) ?? _scene.Viewport.GetWorldViewRect();
		float newScale = Mathx.Max(size.Y / (worldViewRect.Size.Y / Node.WorldUniformScale), size.X / (worldViewRect.Size.X / Node.WorldUniformScale));
		return TransformWorldScaleToFrame(newScale);
	}

	/// <summary>
	/// Updates this component's logic. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's Updateables collection.
	/// </summary>
	protected override void Update(SceneRoot root)
	{
		if (FrameOfReference != null)
		{
			if (!FrameOfReference.ExistsInScene(RootNode))
			{
				SetFrameOfReference(null);
			}
			else if (AllowBreakFrameOfReference())
			{
				if (_frameOfReferenceWasSignificant && !FrameOfReference.IsSignificant)
				{
					SetFrameOfReference(null);
				}
				else if (FrameOfReference.ShouldCancel(this))
				{
					SetFrameOfReference(null);
				}
			}
		}
		if (FrameOfRotation != null)
		{
			if (!FrameOfRotation.ExistsInScene(RootNode))
			{
				SetFrameOfRotation(null);
			}
			else if (AllowBreakFrameOfRotation())
			{
				if (_frameOfRotationWasSignificant && !FrameOfRotation.IsSignificant)
				{
					SetFrameOfRotation(null);
				}
				else if (FrameOfRotation.ShouldCancel(this))
				{
					SetFrameOfRotation(null);
				}
			}
		}
		TrackFocusTargets();
		TrackTargetRotation();
		TrackTargetZoom();
	}

	/// <summary>
	/// Returns whether the current frame of reference is allowed to be broken.
	/// </summary>
	protected virtual bool AllowBreakFrameOfReference()
	{
		return true;
	}

	/// <summary>
	/// Returns whether the current frame of rotation is allowed to be broken.
	/// </summary>
	protected virtual bool AllowBreakFrameOfRotation()
	{
		return true;
	}

	/// <summary>
	/// Updates the location of this view controller to track any current focus targets.
	/// </summary>
	private void TrackFocusTargets()
	{
		Vector2 focusTargetWorldOffset = GetFocusTargetWorldOffset();
		using TempList<IFocusTarget> toRemove = TempList<IFocusTarget>.Alloc();
		foreach (var (target, wasSignificant) in _focusTargets)
		{
			if (!target.ExistsInScene(RootNode) || (wasSignificant && !target.IsSignificant) || (_cancelOnArrival && Node.WorldLocation.DistanceSquaredTo(target.WorldCenter + focusTargetWorldOffset) < 0.001f && Mathx.Abs(FRZoomScale - FRTargetZoomScale) < 0.01f))
			{
				if (target is Ship ship)
				{
					ship.StructureContiguity.ShipSplit -= OnFocusedShipSplit;
				}
				toRemove.Add(target);
			}
		}
		if (toRemove.Count > 0)
		{
			foreach (IFocusTarget target2 in toRemove)
			{
				_focusTargets.Remove(target2);
			}
			FocusChanged?.Invoke(this, EventArgs.Empty);
		}
		if (_focusTargets.Count == 0)
		{
			return;
		}
		Vector2 targetWorldPos = Vector2.Zero;
		Vector2 targetWorldVel = Vector2.Zero;
		foreach (IFocusTarget target3 in _focusTargets.Keys)
		{
			targetWorldPos += target3.WorldCenter;
			targetWorldVel += target3.WorldVelocity;
		}
		targetWorldPos /= _focusTargets.Count;
		targetWorldVel /= _focusTargets.Count;
		targetWorldPos += focusTargetWorldOffset;
		if (FrameOfReference != null)
		{
			targetWorldVel -= FrameOfReference.GetVelocityAtWorldPoint(Node.WorldLocation);
		}
		Vector2 targetFramePos = TransformWorldPointToFrame(targetWorldPos);
		Vector2 targetFrameVel = TransformWorldOffsetToFrame(targetWorldVel);
		FRLocation = new Vector2(Mathx.ReconcileToward(FRLocation.X, targetFramePos.X, targetFrameVel.X * (float)RootNode.Clock.DeltaTime), Mathx.ReconcileToward(FRLocation.Y, targetFramePos.Y, targetFrameVel.Y * (float)RootNode.Clock.DeltaTime));
		float t = Mathx.SmoothDamp(App.Clock.DeltaTime, Rules.FollowFactor);
		float dist = (targetFramePos - FRLocation).Length * t;
		FRLocation = FRLocation.TranslateToward(in targetFramePos, dist);
	}

	/// <summary>
	/// Smoothly matches the current FRTargetRotation.
	/// </summary>
	private void TrackTargetRotation()
	{
		float t = Mathx.SmoothDamp(App.Clock.DeltaTime, Rules.FollowFactor);
		Angle angle = (float)FRRotation.AngularDistanceTo(FRTargetRotation) * t;
		FRRotation = FRRotation.RotateToward(FRTargetRotation, angle);
	}

	/// <summary>
	/// Smoothly matches the current TargetZoomScale.
	/// </summary>
	private void TrackTargetZoom()
	{
		float curScale = FRZoomScale;
		if (!FRTargetZoomScale.Equals(curScale))
		{
			Vector2 preZoomPoint = GetFRZoomLocation();
			_isSettingNodeTransform = true;
			Vector2 pixelSize = FRTargetZoomScale / (Vector2)_scene.Viewport.GetViewportRect().Size;
			float minPixelSize = Mathx.Min(pixelSize.X, pixelSize.Y);
			if (Mathx.Abs(FRTargetZoomScale - FRZoomScale) < minPixelSize)
			{
				FRZoomScale = FRTargetZoomScale;
			}
			else
			{
				FRZoomScale = Mathx.MoveToward(curScale, FRTargetZoomScale, Rules.MouseWheelZoomSpeed * Settings.MouseWheelZoomSpeed.Squared() * (float)App.Clock.DeltaTime * Mathx.Abs(curScale - FRTargetZoomScale));
			}
			Vector2 postZoomPoint = GetFRZoomLocation();
			FRLocation += preZoomPoint - postZoomPoint;
			_isSettingNodeTransform = false;
		}
	}

	/// <summary>
	/// Returns the frame-relative point around which the view will zoom in and out.
	/// </summary>
	protected virtual Vector2 GetFRZoomLocation()
	{
		return FRLocation - TransformWorldOffsetToFrame(GetFocusTargetWorldOffset());
	}

	/// <summary>
	/// Called when this SceneComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		_frZoomScale = TransformWorldScaleToFrame(Node.UniformScale);
		FRTargetZoomScale = _frZoomScale;
		if (_scene.Game != null)
		{
			_zoomSoundInstance = App.Audio.Play(Rules.ZoomClickSound.Sounds?[0], speed: Rules.ZoomClickSound.SpeedRange.Max, audioGroup: AudioGroups.Interface, volume: 0f, start: default, loop: true);
		}
		Node.LocalTransformChanged += OnNodeLocalTransformChanged;
		Node.WorldTransformChanged += OnNodeWorldTransformChanged;
		OnNodeWorldTransformChanged(null, null);
	}

	/// <summary>
	/// Called when this SceneComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		if (_scene.Game != null)
		{
			_zoomSoundInstance.Stop();
			_zoomSoundInstance = null;
		}
		Node.LocalTransformChanged -= OnNodeLocalTransformChanged;
		Node.WorldTransformChanged -= OnNodeWorldTransformChanged;
	}

	/// <summary>
	/// Called when the attached node's local transform has changed.
	/// </summary>
	private void OnNodeLocalTransformChanged(object? sender, EventArgs e)
	{
		if (!_isSettingNodeTransform)
		{
			FRTargetZoomScale = FRZoomScale;
		}
	}

	/// <summary>
	/// Called when the attached node's world transform has changed.
	/// </summary>
	private void OnNodeWorldTransformChanged(object? sender, EventArgs? e)
	{
		if (!_isSettingNodeTransform)
		{
			_frLocation = TransformWorldPointToFrame(Node.WorldLocation);
			_frRotation = TransformWorldDirectionToFrame(Node.WorldRotation);
			_frZoomScale = TransformWorldScaleToFrame(Node.WorldUniformScale);
		}
	}

	/// <summary>
	/// Called when the world transform of the current frame of reference has changed.
	/// </summary>
	private void OnFrameWorldTransformChanged(object? sender, EventArgs e)
	{
		_isSettingNodeTransform = true;
		try
		{
			Node.WorldLocation = TransformFramePointToWorld(_frLocation);
			Node.WorldUniformScale = TransformFrameScaleToWorld(_frZoomScale);
		}
		catch
		{
			Logger.Log("_frLocation: " + _frLocation);
			Logger.Log("_frZoomScale: " + _frZoomScale);
			Logger.Log("FrameOfReference: " + FrameOfReference);
			Logger.Log("FrameOfReference Type: " + FrameOfReference?.GetType());
			if (FrameOfReference is SceneNode node)
			{
				Logger.Log("FrameOfReference.Location: " + node.Location);
				Logger.Log("FrameOfReference.WorldLocation: " + node.WorldLocation);
				Logger.Log("FrameOfReference.Rotation: " + node.Rotation);
				Logger.Log("FrameOfReference.WorldRotation: " + node.WorldRotation);
				Logger.Log("FrameOfReference.Scale: " + node.Scale);
				Logger.Log("FrameOfReference.WorldScale: " + node.WorldScale);
			}
			throw;
		}
		_isSettingNodeTransform = false;
	}

	/// <summary>
	/// Called when the world rotation of the current frame of rotation has changed.
	/// </summary>
	private void OnFrameWorldRotationChanged(object? sender, EventArgs e)
	{
		_isSettingNodeTransform = true;
		Node.WorldRotation = TransformFrameDirectionToWorld(_frRotation);
		_isSettingNodeTransform = false;
	}

	/// <summary>
	/// Called when the current frame of reference is split into another ship.
	/// </summary>
	private void OnFrameOfReferenceShipSplit(Ship oldShip, Ship newShip)
	{
		if (ShouldTransferFocus(oldShip, newShip))
		{
			SetFrameOfReference(newShip);
		}
	}

	/// <summary>
	/// Called when the current frame of rotation is split into another ship.
	/// </summary>
	private void OnFrameOfRotationShipSplit(Ship oldShip, Ship newShip)
	{
		if (ShouldTransferFocus(oldShip, newShip))
		{
			SetFrameOfRotation(newShip);
		}
	}

	/// <summary>
	/// Called when a currently-focused ship is split into another ship.
	/// </summary>
	private void OnFocusedShipSplit(Ship oldShip, Ship newShip)
	{
		if (ShouldTransferFocus(oldShip, newShip))
		{
			_focusTargets.Remove(oldShip);
			oldShip.StructureContiguity.ShipSplit -= OnFocusedShipSplit;
			_focusTargets.Add(newShip, newShip.IsSignificant);
			newShip.StructureContiguity.ShipSplit += OnFocusedShipSplit;
			FocusChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Returns whether focus should be transferred from an existing ship to a new ship after it splits.
	/// </summary>
	private static bool ShouldTransferFocus(Ship oldShip, Ship newShip)
	{
		if (!oldShip.IsSignificant)
		{
			if (!newShip.IsSignificant)
			{
				return newShip.Parts.Mass > oldShip.Parts.Mass;
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns the world-relative offset that should be added to the locations of focused objects.
	/// </summary>
	protected virtual Vector2 GetFocusTargetWorldOffset()
	{
		return Vector2.Zero;
	}

	/// <summary>
	/// Can be overriden in a derived class to put a bound on the FRLocation.
	/// </summary>
	private Vector2 ClampFRLocation(Vector2 frLoc)
	{
		Vector2 worldLoc = TransformFramePointToWorld(frLoc);
		Vector2 newWorldLoc = _scene.ClampWorldViewLoc(worldLoc);
		if (newWorldLoc != worldLoc)
		{
			return TransformWorldPointToFrame(newWorldLoc);
		}
		return frLoc;
	}
}
