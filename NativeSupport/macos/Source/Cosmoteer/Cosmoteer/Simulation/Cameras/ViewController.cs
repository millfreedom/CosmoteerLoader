using Cosmoteer.Game;
using Cosmoteer.Input;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Scene2D;

namespace Cosmoteer.Simulation.Cameras;

/// <summary>
/// Allows the user to pan, rotate, and zoom the attached camera node.
/// </summary>
internal class ViewController : BaseViewController
{
	private AutoTrackingFrameOfReference? _autoFrame;

	private Vector2? _prevFRMouseLoc;

	private IntVector2? _middleClickStartScreenLoc;

	/// <summary>
	/// Gets or sets whether mouse panning should be temporarily disabled.
	/// </summary>
	public bool DisablePanByMouse { get; set; }

	/// <summary>
	/// Gets or sets whether zooming into and out of the mouse cursor should be suppressed until the target zoom scale is reached.
	/// </summary>
	public bool TempSuppressZoomAtCursor { get; set; }

	/// <summary>
	/// Creates a new ViewController.
	/// </summary>
	public ViewController(IViewControllerScene scene, CameraRules rules)
		: base(scene, rules)
	{
		InputBucket = 1;
		FrameOfReferenceChanged += OnFrameOfReferenceChanged;
	}

	/// <summary>
	/// Handles user input. By overriding this method, this component will be automatically inserted into the
	/// SceneRoot's Inputables collection.
	/// </summary>
	protected override void Input(Vector2 worldMouseLoc, SceneViewport viewport, SceneRoot root)
	{
		ApplyPan(GetTotalLocalPan());
		ApplyRotation(GetTotalRotation());
		ApplyZoom(GetTotalZoom());
		bool oldWorldMouseInputEnabled = Inputs.WorldMouseInputEnabled;
		if (!_middleClickStartScreenLoc.HasValue)
		{
			GameRoot? game = _scene.Game;
			if (game == null || !game.Gui.IsMouseOverIndicator)
			{
				goto IL_005b;
			}
		}
		Inputs.WorldMouseInputEnabled = true;
		goto IL_005b;
		IL_005b:
		ZoomByMouseWheel();
		FocusWithMiddleMouseButton(oldWorldMouseInputEnabled);
		PanByMouseDrag();
		Inputs.WorldMouseInputEnabled = oldWorldMouseInputEnabled;
		if (Inputs.View.ResetRotation.WasPressed)
		{
			bool hasOpenToolbox = _scene.Game?.Gui.ShipGui.HasOpenToolbox ?? false;
			if (FRTargetRotation != Direction.Zero || (!hasOpenToolbox && FrameOfRotation != null))
			{
				if (!hasOpenToolbox)
				{
					SetFrameOfRotation(null);
				}
				FRTargetRotation = Direction.Zero;
			}
		}
		ApplyAutoTracking();
	}

	/// <summary>
	/// Updates this component's logic. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's Updateables collection.
	/// </summary>
	protected override void Update(SceneRoot root)
	{
		base.Update(root);
		_autoFrame?.Update();
		if (TempSuppressZoomAtCursor && FRTargetZoomScale.Equals(FRZoomScale))
		{
			TempSuppressZoomAtCursor = false;
		}
	}

	/// <summary>
	/// Returns the total amount to pan using the mouse and keyboard in local coordinates.
	/// Drag to pan is handled separately.
	/// </summary>
	private Vector2 GetTotalLocalPan()
	{
		Vector2 totalPan = Vector2.Zero;
		if (_scene.Game?.Gui.GetSelectionState()?.DisablePanUsingKeys != true)
		{
			if ((bool)Inputs.View.PanLeft)
			{
				totalPan.X -= Settings.KeyboardPanSpeed * (float)App.Clock.DeltaTime;
			}
			if ((bool)Inputs.View.PanRight)
			{
				totalPan.X += Settings.KeyboardPanSpeed * (float)App.Clock.DeltaTime;
			}
			if ((bool)Inputs.View.PanUp)
			{
				totalPan.Y -= Settings.KeyboardPanSpeed * (float)App.Clock.DeltaTime;
			}
			if ((bool)Inputs.View.PanDown)
			{
				totalPan.Y += Settings.KeyboardPanSpeed * (float)App.Clock.DeltaTime;
			}
		}
		if (App.Window.IsFocused && !DisablePanByMouse && _scene.Game?.Gui.GetSelectionState()?.DisablePanUsingMouse != true)
		{
			int borderThickness = (int)((float)Rules.MousePanBorderThickness * GuiRoot.GlobalUIScale);
			if (Settings.EdgePanMode == EdgePanMode.EightWay)
			{
				if ((int)App.Mouse.Location.X < borderThickness)
				{
					totalPan.X -= Settings.EdgePanSpeed * (float)App.Clock.DeltaTime;
				}
				if ((int)App.Mouse.Location.X >= App.Window.Size.X - borderThickness)
				{
					totalPan.X += Settings.EdgePanSpeed * (float)App.Clock.DeltaTime;
				}
				if ((int)App.Mouse.Location.Y < borderThickness)
				{
					totalPan.Y -= Settings.EdgePanSpeed * (float)App.Clock.DeltaTime;
				}
				if ((int)App.Mouse.Location.Y >= App.Window.Size.Y - borderThickness)
				{
					totalPan.Y += Settings.EdgePanSpeed * (float)App.Clock.DeltaTime;
				}
			}
			else if (Settings.EdgePanMode == EdgePanMode.Analog)
			{
				IntRect screenRect = new IntRect(in IntVector2.Zero, App.Window.Size);
				if (!screenRect.Inflate(-borderThickness, -borderThickness).Contains((IntVector2)App.Mouse.Location))
				{
					Direction dir = ((Vector2)screenRect.IntCenter).DirectionTo((Vector2)App.Mouse.Location);
					totalPan += Vector2.FromAngle(dir) * Settings.EdgePanSpeed * App.Clock.DeltaTime;
				}
			}
		}
		return totalPan;
	}

	/// <summary>
	/// Returns the total amount to rotate the camera around its origin.
	/// </summary>
	private Angle GetTotalRotation()
	{
		if (_scene.Game?.Gui.GetSelectionState()?.DisableRotateUsingKeys == true)
		{
			return Angle.Zero;
		}
		Angle totalRot = Angle.Zero;
		if ((bool)Inputs.View.RotateRight)
		{
			totalRot = (float)totalRot + (float)App.Clock.DeltaTime;
		}
		if ((bool)Inputs.View.RotateLeft)
		{
			totalRot = (float)totalRot - (float)App.Clock.DeltaTime;
		}
		return (float)totalRot * (float)Settings.KeyboardRotSpeed;
	}

	/// <summary>
	/// Returns the total amount to zoom in and out of the center of the screen.
	/// Mouse wheel zooming is handled specially.
	/// </summary>
	private float GetTotalZoom()
	{
		if (_scene.Game?.Gui.GetSelectionState()?.DisableCameraZoom == true)
		{
			return 0f;
		}
		if ((bool)Inputs.View.ZoomMin)
		{
			return float.PositiveInfinity;
		}
		if ((bool)Inputs.View.ZoomMax)
		{
			return 0f;
		}
		float totalZoom = 0f;
		if ((bool)Inputs.View.ZoomOut)
		{
			totalZoom += App.Clock.DeltaTime;
		}
		if ((bool)Inputs.View.ZoomIn)
		{
			totalZoom -= App.Clock.DeltaTime;
		}
		return Mathx.Pow(Settings.KeyboardZoomSpeed.Squared(), totalZoom);
	}

	/// <summary>
	/// Applies the auto-tracking frame of reference if appropriate.
	/// </summary>
	private void ApplyAutoTracking()
	{
		if (_scene is SimRoot sim)
		{
			if (_autoFrame == null)
			{
				_autoFrame = new AutoTrackingFrameOfReference(sim);
				_autoFrame.Parent = sim;
			}
			if (FrameOfReference == null)
			{
				SetFrameOfReference(_autoFrame);
			}
		}
		else if (_autoFrame != null)
		{
			_autoFrame.Parent = null;
			_autoFrame = null;
		}
	}

	/// <summary>
	/// Applies the specified local-relative pan to the camera's position.
	/// </summary>
	private void ApplyPan(Vector2 pan)
	{
		if (pan != Vector2.Zero)
		{
			ClearFocus(!Settings.StickyFocus && !(FrameOfReference is UnbreakableFrameOfReference));
			Vector2 worldPan = Node.TransformOffsetToWorld(pan);
			Vector2 framePan = TransformWorldOffsetToFrame(worldPan);
			FRLocation += framePan;
		}
	}

	/// <summary>
	/// Applies the specified rotation to the camera's rotation.
	/// </summary>
	private void ApplyRotation(Angle rot)
	{
		if (rot != Angle.Zero)
		{
			FRRotation += (float)rot;
			FRTargetRotation = FRRotation;
		}
	}

	/// <summary>
	/// Applies the specified zoom to the camera's scale.
	/// </summary>
	private void ApplyZoom(float zoom)
	{
		if (!zoom.Equals(1f))
		{
			float curScale = FRZoomScale;
			curScale *= zoom;
			curScale = (FRZoomScale = Mathx.Clamp(curScale, FRMinZoomScale, FRMaxZoomScale));
			FRTargetZoomScale = curScale;
		}
	}

	/// <summary>
	/// Allows the player to zoom the view using the mouse wheel.
	/// </summary>
	private void ZoomByMouseWheel()
	{
		if (Settings.EnableMouseWheelZoom && _scene.Game?.Gui.GetSelectionState()?.DisableCameraZoom != true && new IntRect(in IntVector2.Zero, App.Window.Size).Contains((IntVector2)App.Mouse.Location))
		{
			GameRoot? game = _scene.Game;
			float wheelVel = ((game != null && game.Gui.Minimap.IsMouseOver) ? Inputs.View.UIWheelZoom : Inputs.View.WheelZoom);
			if (!wheelVel.Equals(0f))
			{
				FRTargetZoomScale *= Mathx.Pow(Settings.MouseWheelZoomSpeed.Squared(), -Mathx.Sign(wheelVel));
				FRTargetZoomScale = Mathx.Clamp(FRTargetZoomScale, FRMinZoomScale, FRMaxZoomScale);
			}
		}
	}

	/// <summary>
	/// Allows the player to focus on a ship, part, or point in space by clicking on it with the middle mouse button.
	/// </summary>
	private void FocusWithMiddleMouseButton(bool allowFocus)
	{
		if (_scene.Game?.Gui.GetSelectionState()?.DisablePanUsingMouse == true)
		{
			return;
		}
		if (Inputs.View.DragFocus.WasPressed)
		{
			_middleClickStartScreenLoc = App.Mouse.Location;
		}
		else if (allowFocus && Inputs.View.DragFocus.WasReleased && !HasMiddleDragged())
		{
			Ship ship = (_scene as SimRoot)?.PlayerInput.GetShipUnderCursor();
			if (ship != null)
			{
				Part part;
				if ((FrameOfReference == ship || ship.WorldBoundingCircle.Contains(Node.WorldLocation)) && (part = ship.Sim.PlayerInput.GetPartUnderCursor(ship)) != null)
				{
					FocusOn(part, Inputs.Game.AppendSelection, playSound: true);
					SetFrameOfReference(ship);
					if ((bool)Inputs.View.FocusCursorMode)
					{
						SetFrameOfRotation(ship, keepWorldRotation: true, resetTargetRotation: true);
					}
				}
				else
				{
					FocusOn(ship, Inputs.Game.AppendSelection, playSound: true, cancelOnArrival: false, setFrameOfReference: true, Inputs.View.FocusCursorMode, zeroFRRotation: true, clearFrameOfReference: false, clearFrameOfRotation: true);
				}
			}
			else
			{
				FixedPointFocusTarget target = new FixedPointFocusTarget(FRMouseLoc, FrameOfReference, this);
				FocusOn(target, append: false, playSound: true, cancelOnArrival: true);
			}
			_middleClickStartScreenLoc = null;
		}
		else if (!Inputs.View.DragFocus)
		{
			_middleClickStartScreenLoc = null;
		}
	}

	/// <summary>
	/// Allows the player to pan the view by dragging the mouse.
	/// </summary>
	private void PanByMouseDrag()
	{
		if (_scene.Game?.Gui.GetSelectionState()?.DisablePanUsingMouse == true)
		{
			return;
		}
		if ((bool)Inputs.View.DragFocus && HasMiddleDragged())
		{
			if (_prevFRMouseLoc.HasValue)
			{
				ClearFocus(!Settings.StickyFocus && !(FrameOfReference is UnbreakableFrameOfReference));
				Vector2 frMouseLoc = TransformWorldPointToFrame(_scene.Viewport.TransformScreenPointToWorld(App.Mouse.Location));
				Vector2 delta = _prevFRMouseLoc.Value - frMouseLoc;
				FRLocation += delta;
			}
			Vector2 newFRMouseLoc = TransformWorldPointToFrame(_scene.Viewport.TransformScreenPointToWorld(App.Mouse.Location));
			_prevFRMouseLoc = newFRMouseLoc;
			_middleClickStartScreenLoc = new IntVector2(int.MaxValue, int.MaxValue);
		}
		else
		{
			_prevFRMouseLoc = null;
		}
	}

	/// <summary>
	/// Returns whether the view has been dragged via the middle mouse cursor.
	/// </summary>
	private bool HasMiddleDragged()
	{
		if (!_middleClickStartScreenLoc.HasValue)
		{
			return false;
		}
		IntVector2? middleClickStartScreenLoc = _middleClickStartScreenLoc;
		IntVector2 v = new IntVector2(int.MaxValue, int.MaxValue);
		if (middleClickStartScreenLoc.HasValue && middleClickStartScreenLoc.GetValueOrDefault() == v)
		{
			return true;
		}
		float sqrDist = ((Vector2)_middleClickStartScreenLoc.Value).DistanceSquaredTo((Vector2)App.Mouse.Location);
		return sqrDist > (4f * GuiRoot.GlobalUIScale).Squared();
	}

	/// <summary>
	/// Called whenever the frame of reference has changed.
	/// </summary>
	private void OnFrameOfReferenceChanged(object? sender, ValueChangedEventArgs<IFrameOfReference?> e)
	{
		if (_prevFRMouseLoc.HasValue)
		{
			Vector2 worldLoc = e.OldValue?.TransformPointToWorld(_prevFRMouseLoc.Value) ?? _prevFRMouseLoc.Value;
			_prevFRMouseLoc = e.NewValue?.TransformPointFromWorld(worldLoc) ?? worldLoc;
		}
	}

	/// <summary>
	/// Returns the frame-relative point around which the view will zoom in and out.
	/// </summary>
	protected override Vector2 GetFRZoomLocation()
	{
		if (Inputs.WorldMouseInputEnabled && FocusTargets.Count == 0 && Settings.MouseWheelZoomAtCursor && !TempSuppressZoomAtCursor && (_scene.Game == null || !_scene.Game.Gui.Minimap.IsMouseOver) && _scene.Game?.Gui.GetSelectionState()?.DisablePanUsingKeys != true && (FrameOfReference == null || FrameOfReference.AllowZoomAtCursor))
		{
			Vector2 screenCenter = (Vector2)App.Window.Size / 2f;
			Vector2 screenOffset = (Vector2)App.Mouse.Location - screenCenter;
			Vector2 worldOffset = _scene.Viewport.TransformScreenOffsetToWorld(screenOffset);
			return TransformWorldOffsetToFrame(worldOffset);
		}
		return base.GetFRZoomLocation();
	}

	/// <summary>
	/// Returns the world-relative offset that should be added to the locations of focused objects.
	/// </summary>
	protected override Vector2 GetFocusTargetWorldOffset()
	{
		if (_scene.Game == null)
		{
			return Vector2.Zero;
		}
		return _scene.Game.Gui.GetFocusTargetWorldOffset(_scene.Viewport);
	}
}
