using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Input;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Weapons;
using Cosmoteer.Simulation.Cameras;
using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Pooling;
using Halfling.Scene2D;

namespace Cosmoteer.Game.SelectionStates;

/// <summary>
/// The selection state active when the player is in direct control mode.
/// </summary>
internal class DirectControlState : BaseSelectionState
{
	/// <summary>
	/// A scene node on which the camera can be focused.
	/// </summary>
	private class FocusNode : SceneNode, IFocusTarget, IFrameOfReference
	{
		private readonly DirectControlState _dcs;

		/// <summary>
		/// Gets the ship that this node is tracking.
		/// </summary>
		public Ship Ship { get; }

		/// <summary>
		/// Gets the world-relative location of this object.
		/// </summary>
		Halfling.Geometry.Vector2 IFocusTarget.WorldCenter => WorldLocation;

		/// <summary>
		/// Gets the world-relative velocity of this object.
		/// </summary>
		Halfling.Geometry.Vector2 IFocusTarget.WorldVelocity => Ship.Physics.Body?.LinearVelocity ?? ((System.Numerics.Vector2)Halfling.Geometry.Vector2.Zero);

		/// <summary>
		/// Gets whether this object is "significant".
		/// Objects that were significant and become insignificant will automatically lose focus.
		/// </summary>
		bool IFocusTarget.IsSignificant => _dcs.IsSelected;

		/// <summary>
		/// Gets whether this object is "significant".
		/// Objects that were significant and become insignificant will automatically lose focus.
		/// </summary>
		bool IFrameOfReference.IsSignificant => _dcs.IsSelected;

		/// <summary>
		/// Gets whether the player can zoom in-and-out relative to the mouse cursor when this frame of reference is active.
		/// </summary>
		bool IFrameOfReference.AllowZoomAtCursor => false;

		/// <summary>
		/// Gets the frame of reference to use for the selection rect.
		/// </summary>
		IFrameOfReference IFrameOfReference.SelectionRectFrameOfReference => Ship;

		/// <summary>
		/// Creates a new FocusNode for the specified DirectControlInput.
		/// </summary>
		public FocusNode(DirectControlState dcs, Ship ship)
		{
			if (dcs == null)
			{
				throw new ArgumentNullException("dcs");
			}
			if (ship == null)
			{
				throw new ArgumentNullException("ship");
			}
			_dcs = dcs;
			Ship = ship;
		}

		/// <summary>
		/// Returns whether this object currently exists in the specified scene and should be followed.
		/// </summary>
		bool IFocusTarget.ExistsInScene(SceneRoot scene)
		{
			return _dcs.IsSelected;
		}

		/// <summary>
		/// Returns whether this frame of reference currently exists in the specified scene and should be followed.
		/// </summary>
		bool IFrameOfReference.ExistsInScene(SceneRoot scene)
		{
			return _dcs.IsSelected;
		}

		/// <summary>
		/// Given the specified view controller, returns whether this frame of reference should be canceled.
		/// </summary>
		bool IFrameOfReference.ShouldCancel(BaseViewController viewController)
		{
			return !_dcs.IsSelected;
		}

		/// <summary>
		/// Returns the world-relative velocity of this frame-of-reference at the specified world-relative point.
		/// </summary>
		Halfling.Geometry.Vector2 IFrameOfReference.GetVelocityAtWorldPoint(Halfling.Geometry.Vector2 point)
		{
			return Ship.Physics.Body?.LinearVelocity ?? ((System.Numerics.Vector2)Halfling.Geometry.Vector2.Zero);
		}

		Halfling.Geometry.Vector2 IFrameOfReference.TransformPointToWorld(Halfling.Geometry.Vector2 point)
		{
			return TransformPointToWorld(point);
		}

		Halfling.Geometry.Vector2 IFrameOfReference.TransformPointFromWorld(Halfling.Geometry.Vector2 point)
		{
			return TransformPointFromWorld(point);
		}

		Halfling.Geometry.Vector2 IFrameOfReference.TransformOffsetToWorld(Halfling.Geometry.Vector2 offset)
		{
			return TransformOffsetToWorld(offset);
		}

		Halfling.Geometry.Vector2 IFrameOfReference.TransformOffsetFromWorld(Halfling.Geometry.Vector2 offset)
		{
			return TransformOffsetFromWorld(offset);
		}

		T IFrameOfReference.TransformShapeToWorld<T>(T shape)
		{
			return TransformShapeToWorld(shape);
		}

		T IFrameOfReference.TransformShapeFromWorld<T>(T shape)
		{
			return TransformShapeFromWorld(shape);
		}

		float IFrameOfReference.TransformScaleToWorld(float scale)
		{
			return TransformScaleToWorld(scale);
		}

		float IFrameOfReference.TransformScaleFromWorld(float scale)
		{
			return TransformScaleFromWorld(scale);
		}
	}

	private FocusNode? _focus;

	private Ship? _prevShip;

	private Direction? _rotOffset;

	private ObjectID _rotOffsetShipID;

	private bool? _setRotOffset;

	private Halfling.Geometry.Vector2 _smoothedScreenMouseLoc;

	private Ship? _hardTarget;

	private bool _hasMovedCursorOffUI;

	/// <summary>
	/// Gets of direct control is active
	/// </summary>
	public bool IsDirectControlActive
	{
		get
		{
			if (IsTempDisabled)
			{
				return !Inputs.View.DragFocus;
			}
			return true;
		}
	}

	/// <summary>
	/// Gets whether one of the ship dc movement keys are pressed
	/// </summary>
	public bool IsDirectControlInputPressed
	{
		get
		{
			if (!Inputs.Game.DirectControlRotateLeft && !Inputs.Game.DirectControlRotateRight && !Inputs.Game.DirectControlForward && !Inputs.Game.DirectControlReverse && !Inputs.Game.DirectControlStrafeRight)
			{
				return Inputs.Game.DirectControlStrafeLeft;
			}
			return true;
		}
	}

	/// <summary>
	/// Gets whether camera panning using keys should be disabled.
	/// </summary>
	public override bool DisablePanUsingKeys
	{
		get
		{
			if (IsDirectControlActive)
			{
				return IsDirectControlInputPressed;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether camera panning using mouse should be disabled.
	/// </summary>
	public override bool DisablePanUsingMouse
	{
		get
		{
			if (IsDirectControlActive)
			{
				return Settings.DirectControlLockCameraToShip;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether camera rotating using keys should be disabled.
	/// </summary>
	public override bool DisableRotateUsingKeys
	{
		get
		{
			if (IsDirectControlActive)
			{
				if (!IsDirectControlInputPressed)
				{
					return Settings.DirectControlAutoRotateView;
				}
				return true;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether pieces of ships that split off should be allowed to be selected.
	/// </summary>
	public override bool DisableSplitShipSelection => true;

	/// <summary>
	/// Gets whether the player should be able to use hotkeys to select ships.
	/// </summary>
	public override bool AllowShipSelectionHotkeys => true;

	/// <summary>
	/// Gets whether the player should be able to use hotkeys to select parts.
	/// </summary>
	public override bool AllowPartSelectionHotkeys => true;

	/// <summary>
	/// Gets whether this state being active will still allow the player to be able to interact with the miniview in the standard ways.
	/// </summary>
	public override bool AllowStandardMiniviewInteraction => true;

	/// <summary>
	/// Gets whether this selection state has been temporarily disabled and should be treated as if it is not active.
	/// </summary>
	public override bool IsTempDisabled => Inputs.Game.SelectParts;

	/// <summary>
	/// Creates a new DirectControlInput.
	/// </summary>
	public DirectControlState(GameRoot game)
		: base(game)
	{
	}

	/// <summary>
	/// Will be called when this selection state is selected.
	/// </summary>
	public override void OnSelected()
	{
		Sim.BeforeFixedUpdate += OnFixedUpdate;
		Sim.Camera.ViewController.BeforeUpdate += OnUpdateCamera;
		Sim.Camera.ViewController.FocusChanged += OnCameraFocusChanged;
		Sim.BeforeInput += OnHandleHotkeys;
		_smoothedScreenMouseLoc = App.Mouse.Location;
		_hasMovedCursorOffUI = false;
		if (!Settings.DirectControlLockCameraToShip)
		{
			Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
			if (ship != null)
			{
				Sim.Camera.ViewController.FocusOn(ship, append: false, playSound: false, cancelOnArrival: false, setFrameOfReference: true);
			}
		}
		OnFixedUpdate(null, null);
	}

	/// <summary>
	/// Will be called when this selection state is deselected.
	/// </summary>
	public override void OnDeselected()
	{
		Sim.BeforeFixedUpdate -= OnFixedUpdate;
		Sim.Camera.ViewController.BeforeUpdate -= OnUpdateCamera;
		Sim.Camera.ViewController.FocusChanged -= OnCameraFocusChanged;
		Sim.BeforeInput -= OnHandleHotkeys;
		_rotOffset = null;
		_rotOffsetShipID = default;
		_setRotOffset = null;
		_hardTarget = null;
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship != null)
		{
			Sim.Camera.ViewController.FocusOn(ship, append: false, playSound: false, cancelOnArrival: false, setFrameOfReference: true);
		}
		Sim.Camera.ViewController.SetFrameOfRotation(null);
		CancelAllDirectControlCommands();
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	public override void Input()
	{
		Ship ourShip = Sim.PlayerInput.GetSingleSelectedShip();
		if (ourShip == null)
		{
			return;
		}
		if (Settings.DirectControlEnableWeapons)
		{
			Game.Cursor = Game.Gui.Rules.DirectControlAimCursor;
		}
		else
		{
			Game.Cursor = Game.Gui.Rules.DirectControlAimDisabledCursor;
		}
		if (!Settings.DirectControlEnableWeapons && Inputs.Game.Command.WasPressed)
		{
			CommandContext context = Sim.PlayerInput.GetCommandContext(allowShip: false, allowPart: true, allowNugget: false);
			if (context is CommandContext.PartContext partContext)
			{
				Part targetPart = partContext.Part;
				if (targetPart != null && targetPart.Ship.DefaultToAttack)
				{
					Sim.PlayerInput.HandleWeaponTargetContextClicked(targetPart, Inputs.Game.AppendSelection);
				}
			}
		}
		CullHardTarget();
		if (!Inputs.Game.DirectControlLockTarget.WasPressed)
		{
			return;
		}
		if (_hardTarget != null)
		{
			_hardTarget = null;
			App.Audio.Play(Game.Rules.GameGui.DirectControlHardTargetSound, AudioGroups.Interface);
		}
		else
		{
			_hardTarget = GetClosestPotentialShipTarget(ourShip, Sim.WorldMouseLoc);
			if (_hardTarget != null)
			{
				App.Audio.Play(Game.Rules.GameGui.DirectControlHardTargetSound, AudioGroups.Interface);
			}
		}
		OnFixedUpdate(null, null);
	}

	/// <summary>
	/// Draws the state immediately before the scene is drawn.
	/// </summary>
	public override void DrawUnderlay()
	{
		Ship ourShip = Sim.PlayerInput.GetSingleSelectedShip();
		if (ourShip == null)
		{
			return;
		}
		if (Settings.DirectControlShowWeaponCoverage && ourShip.Commands.CurDisplayedCommand is DirectControlCommand dcc)
		{
			dcc.DrawWeaponCoverage();
		}
		if (_hardTarget != null)
		{
			Circle shipCircle = ShipInfoOverlayRenderer.GetShipSelectionCircle(_hardTarget, showBlueprints: false, showRedprints: false);
			Color color = Settings.GetCurrentEnemyColor();
			Game.Rules.GameGui.DirectControlHardTargetCircle.Draw(shipCircle, Sim.Camera.UniformScale, color);
			Sim.Overlays.ShipInfoOverlayRenderer.UpdateSmoothedVelocities(_hardTarget, App.Clock.DeltaTime);
			Sim.Overlays.ShipInfoOverlayRenderer.DrawVelocitiesSmoothed(_hardTarget, color, shipCircle, ShipInfoOverlayRenderer.ShipDisplayCategory.DirectControlTarget);
			return;
		}
		Ship softTarget = GetClosestPotentialShipTarget(ourShip, Sim.WorldMouseLoc);
		if (softTarget != null)
		{
			Circle shipCircle2 = ShipInfoOverlayRenderer.GetShipSelectionCircle(softTarget, showBlueprints: false, showRedprints: false);
			Color color2 = (softTarget.CanBeDamagedBy(ourShip, null) ? Settings.GetCurrentEnemyColor() : Settings.GetCurrentNeutralColor());
			Game.Rules.GameGui.DirectControlSoftTargetCircle.Draw(shipCircle2, Sim.Camera.UniformScale, color2);
			Sim.Overlays.ShipInfoOverlayRenderer.UpdateSmoothedVelocities(softTarget, App.Clock.DeltaTime);
			Sim.Overlays.ShipInfoOverlayRenderer.DrawVelocitiesSmoothed(softTarget, color2, shipCircle2, ShipInfoOverlayRenderer.ShipDisplayCategory.DirectControlTarget);
		}
	}

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	public override void DrawOverlay()
	{
		if (Settings.DirectControlEnableWeapons)
		{
			Part part = Sim.PlayerInput.GetPartUnderCursor();
			if (part != null)
			{
				Sim.Overlays.DrawStatusBarsFor(part);
				if (Settings.PartToolTips)
				{
					Game.Gui.SetGameObjectForToolTip(part);
				}
			}
			return;
		}
		Sim.Overlays.DrawWeaponTargetOverlays(Sim.Camera.WorldUniformScale);
		CommandContext context = Sim.PlayerInput.GetCommandContext(allowShip: false, allowPart: true, allowNugget: false);
		if (context is CommandContext.PartContext partContext)
		{
			Part targetPart = partContext.Part;
			if (targetPart != null)
			{
				Sim.Overlays.DrawWeaponTargetContextOverlay(targetPart, setCursor: false);
			}
		}
	}

	/// <summary>
	/// Called ever frame to update the camera.
	/// </summary>
	private void OnUpdateCamera(object? sender, UpdateEventArgs updateEventArgs)
	{
		if (!IsDirectControlActive || (Game.Gui.Reacted && !_hasMovedCursorOffUI))
		{
			return;
		}
		_hasMovedCursorOffUI = true;
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null || !Settings.DirectControlLockCameraToShip)
		{
			return;
		}
		_smoothedScreenMouseLoc = Halfling.Geometry.Vector2.Lerp(in _smoothedScreenMouseLoc, (Halfling.Geometry.Vector2)App.Mouse.Location, (float)App.Clock.DeltaTime * Sim.Rules.Camera.DirectControlSmoothStrength);
		GetFocusTransform(out var worldOffset, out var zoomScale);
		if (_focus?.Ship != ship)
		{
			_focus = new FocusNode(this, ship);
		}
		_focus.Location = ship.WorldCenter + worldOffset;
		_focus.UniformScale = zoomScale;
		if (!Sim.Camera.ViewController.IsFocusedOn(_focus, only: true))
		{
			Sim.Camera.ViewController.FocusOn(_focus, append: false, playSound: false, cancelOnArrival: false, setFrameOfReference: true, setFrameOfRotation: false, zeroFRRotation: false, clearFrameOfReference: false, Sim.Camera.ViewController.FrameOfRotation != ship);
		}
		if (Settings.DirectControlAutoRotateView)
		{
			if (Sim.Camera.ViewController.FrameOfRotation != ship)
			{
				Sim.Camera.ViewController.SetFrameOfRotation(ship);
			}
			Sim.Camera.ViewController.FRTargetRotation = ship.FlightDirection + Angle.Ninety;
		}
	}

	/// <summary>
	/// Called when the camera's focus has changed.
	/// </summary>
	private void OnCameraFocusChanged(object? sender, EventArgs e)
	{
		if (_focus != null && Settings.DirectControlLockCameraToShip && Sim.Camera.ViewController.FocusTargets.Count > 0 && !Sim.Camera.ViewController.IsFocusedOn(_focus, only: true))
		{
			Sim.Camera.ViewController.FocusOn(_focus, append: false, playSound: false, cancelOnArrival: false, setFrameOfReference: true);
		}
	}

	/// <summary>
	/// Called every fixed update tick to update the direct control command.
	/// </summary>
	private void OnFixedUpdate(object? sender, FixedUpdateEventArgs? e)
	{
		if (IsTempDisabled)
		{
			return;
		}
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship != _prevShip)
		{
			CancelAllDirectControlCommands();
			_prevShip = ship;
		}
		if (ship == null)
		{
			return;
		}
		if (ship.Commands.CurDisplayedCommand is DirectControlCommand curCmd && curCmd.UniqueID.PlayerID != Game.NetManager.LocalPlayerID)
		{
			Game.Gui.StateSelectionManager.ClearSelected();
			return;
		}
		CullHardTarget();
		DirectControlFlags flags = GetFlags();
		Halfling.Geometry.Vector2 worldMouseLoc = Sim.Viewport.TransformScreenPointToWorld(App.Mouse.Location);
		Direction? desiredRot = GetDesiredRotation(ship, worldMouseLoc);
		Halfling.Geometry.Vector2? aimLoc = (Settings.DirectControlEnableWeapons ? new Halfling.Geometry.Vector2?(ship.TransformPointFromWorld(worldMouseLoc)) : ((Halfling.Geometry.Vector2?)null));
		int fireFlags = GetFireWeaponsFlags();
		HashSet<IntVector2> fireOnlyWeapons = GetFireOnlyWeapons(ship);
		Ship shipTarget = GetShipTarget(ship, worldMouseLoc);
		IntVector2? aimAssistTargetLoc = GetAimAssistTarget(shipTarget, worldMouseLoc)?.Location;
		if (ship.Commands.CurDisplayedCommand is DirectControlCommand dcc && dcc.Flags == flags && !(desiredRot != dcc.DesiredRotation))
		{
			Halfling.Geometry.Vector2? vector = aimLoc;
			Halfling.Geometry.Vector2? aimWeaponsAtShipLoc = dcc.AimWeaponsAtShipLoc;
			if (vector.HasValue == aimWeaponsAtShipLoc.HasValue && (!vector.HasValue || !(vector.GetValueOrDefault() != aimWeaponsAtShipLoc.GetValueOrDefault())) && fireFlags == dcc.FireWeaponsFlags && fireOnlyWeapons == dcc.FireOnlyWeapons && shipTarget == dcc.ShipTarget)
			{
				IntVector2? intVector = aimAssistTargetLoc;
				IntVector2? aimAssistTargetLoc2 = dcc.AimAssistTargetLoc;
				if (intVector.HasValue == aimAssistTargetLoc2.HasValue && (!intVector.HasValue || !(intVector.GetValueOrDefault() != aimAssistTargetLoc2.GetValueOrDefault())))
				{
					return;
				}
			}
		}
		DirectControlCommand dcc2 = new DirectControlCommand(ship, ship.Commands.AllocLocalCommandID(), flags, desiredRot, aimLoc, fireFlags, fireOnlyWeapons, shipTarget, aimAssistTargetLoc);
		MPEnqueueCommandsInput mpInput = new MPEnqueueCommandsInput(dcc2, append: false, playLocalSound: false);
		Game.NetManager.EnqueueInput(mpInput);
	}

	/// <summary>
	/// Returns the ship closest to the mouse cursor which weapons should target for the purposes of homing and aim-assist.
	/// </summary>
	private Ship? GetClosestPotentialShipTarget(Ship ourShip, Halfling.Geometry.Vector2 worldMouseLoc)
	{
		var (ship, dist) = Sim.Ships.GetClosest(worldMouseLoc, (Ship s) => s != ourShip && s.DefaultToAttack && s.IsWithinSightOfLocalPlayer);
		if (dist <= Game.Rules.GameGui.DirectControlMaxTargetDistance * Sim.Camera.UniformScale)
		{
			return ship;
		}
		return null;
	}

	/// <summary>
	/// Returns the ship that should be targeted.
	/// </summary>
	private Ship? GetShipTarget(Ship ourShip, Halfling.Geometry.Vector2 worldMouseLoc)
	{
		CullHardTarget();
		if (_hardTarget != null)
		{
			return _hardTarget;
		}
		Ship closest = GetClosestPotentialShipTarget(ourShip, worldMouseLoc);
		if (closest != null && !closest.IsJunk && closest.CanBeDamagedBy(ourShip, null))
		{
			return closest;
		}
		return null;
	}

	/// <summary>
	/// Returns the current target that weapons should aim at, or null to aim at the mouse cursor.
	/// </summary>
	private static Part? GetAimAssistTarget(Ship? shipTarget, Halfling.Geometry.Vector2 worldMouseLoc)
	{
		if (!Settings.DirectControlEnableWeapons || !Settings.DirectControlAimAssist || shipTarget == null)
		{
			return null;
		}
		return shipTarget.Parts.FindClosestToWorldPoint(worldMouseLoc, (Part p) => p.IsWithinSightOfLocalPlayer);
	}

	/// <summary>
	/// Removes the hard target if it doesn't exist, is currently out of sight, or can't be attacked by the local player.
	/// </summary>
	private void CullHardTarget()
	{
		if (_hardTarget != null && (!_hardTarget.ExistsInSim(Sim) || !_hardTarget.CanBeAttackedByLocalPlayer || !_hardTarget.IsWithinSightOfLocalPlayer))
		{
			_hardTarget = null;
		}
	}

	/// <summary>
	/// Returns the flags that indicate how the player is controlling the ship.
	/// </summary>
	private static DirectControlFlags GetFlags()
	{
		DirectControlFlags flags = (DirectControlFlags)0;
		if ((bool)Inputs.Game.DirectControlForward)
		{
			flags |= DirectControlFlags.Forward;
		}
		if ((bool)Inputs.Game.DirectControlReverse)
		{
			flags |= DirectControlFlags.Reverse;
		}
		if ((bool)Inputs.Game.DirectControlStrafeLeft)
		{
			flags |= DirectControlFlags.StrafeLeft;
		}
		if ((bool)Inputs.Game.DirectControlStrafeRight)
		{
			flags |= DirectControlFlags.StrafeRight;
		}
		if ((bool)Inputs.Game.DirectControlRotateLeft)
		{
			flags |= DirectControlFlags.RotateLeft;
		}
		if ((bool)Inputs.Game.DirectControlRotateRight)
		{
			flags |= DirectControlFlags.RotateRight;
		}
		if (Settings.DirectControlAutoBrake != (bool)Inputs.Game.DirectControlBrake)
		{
			flags |= DirectControlFlags.AutoBrake;
		}
		return flags;
	}

	/// <summary>
	/// Returns the desired rotation for the ship, or null if there is no desired rotation.
	/// </summary>
	private Direction? GetDesiredRotation(Ship ship, Halfling.Geometry.Vector2 worldMouseLoc)
	{
		if (ship.UniqueID != _rotOffsetShipID || !Settings.DirectControlAutoFaceCursor)
		{
			_rotOffset = null;
			_rotOffsetShipID = ship.UniqueID;
			_setRotOffset = null;
			if (!Settings.DirectControlAutoFaceCursor)
			{
				return null;
			}
		}
		if (!_setRotOffset.HasValue)
		{
			if (!Inputs.Game.DirectControlRotateLeft && !Inputs.Game.DirectControlRotateRight)
			{
				_setRotOffset = false;
			}
		}
		else if ((bool)Inputs.Game.DirectControlRotateLeft || (bool)Inputs.Game.DirectControlRotateRight)
		{
			_setRotOffset = true;
		}
		Direction baseRot = ship.WorldCenter.DirectionTo(in worldMouseLoc);
		if (_setRotOffset == true && Mathx.Abs(ship.Physics.Body.AngularVelocity) < (float)Angle.FromDegrees(10f))
		{
			_rotOffset = baseRot - (float)ship.Rotation;
			_setRotOffset = false;
		}
		float offset = _rotOffset ?? ship.FlightDirection;
		return baseRot - offset;
	}

	/// <summary>
	/// Returns bitwise flags indicating which weapon bindings should be fired.
	/// </summary>
	private int GetFireWeaponsFlags()
	{
		if (Game.Gui.Reacted || !Settings.DirectControlEnableWeapons)
		{
			return 0;
		}
		int flags = 0;
		for (int i = 0; i < Inputs.Game.DirectControlFireWeapons.Length; i++)
		{
			if ((bool)Inputs.Game.DirectControlFireWeapons[i])
			{
				flags |= 1 << i;
			}
		}
		return flags;
	}

	/// <summary>
	/// Returns a HashSet containing the part locations of only those weapons that should be fired, or null to fire all weapons.
	/// Will return the current DirectControlCommand's HashSet if the selected parts haven't been changed!
	/// </summary>
	private HashSet<IntVector2>? GetFireOnlyWeapons(Ship ship)
	{
		if (Sim.PlayerInput.SelectedParts.Count == 0)
		{
			return null;
		}
		TempHashSet<IntVector2> ret = TempHashSet<IntVector2>.Alloc();
		foreach (Part part in Sim.PlayerInput.SelectedParts)
		{
			if (part.Ship == ship && Weapon.HasOnPart(part))
			{
				ret.Add(part.Location);
			}
		}
		if (ship.Commands.CurDisplayedCommand is DirectControlCommand { FireOnlyWeapons: not null } dcc && ret.SetEquals(dcc.FireOnlyWeapons))
		{
			ret.Dispose();
			return (HashSet<IntVector2>)dcc.FireOnlyWeapons;
		}
		return ret;
	}

	/// <summary>
	/// Outputs the world-relative offset and zoom scale to add to the ship's location. This is where the camera should focus.
	/// </summary>
	private void GetFocusTransform(out Halfling.Geometry.Vector2 worldOffset, out float zoomScale)
	{
		Rect viewportRect = Sim.Viewport.GetViewportRect();
		Halfling.Geometry.Vector2 screenCenter = viewportRect.Center;
		Halfling.Geometry.Vector2 screenOffset = viewportRect.ClampPoint(_smoothedScreenMouseLoc) - screenCenter;
		if (Settings.DirectControlAutoZoomView)
		{
			float normalizedDistance = (screenOffset / viewportRect.Size * 2f).Length;
			float maxZoom = Sim.Camera.ViewController.FRMaxZoomScale / Sim.Camera.ViewController.FRZoomScale;
			float to = Mathx.Min(Sim.Rules.Camera.DirectControlZoomFactor, maxZoom);
			float t = Mathx.InverseLerp(Sim.Rules.Camera.DirectControlZoomDeadZone, 1f, normalizedDistance);
			zoomScale = Mathx.EaseIn(1f, to, t);
		}
		else
		{
			zoomScale = 1f;
		}
		if (Settings.DirectControlViewFollowsCursor)
		{
			worldOffset = screenOffset * (Sim.Rules.Camera.PixelOrthographicFactor / GuiRoot.GlobalUIScale) * (Sim.Camera.ViewController.FRZoomScale * zoomScale) * Sim.Rules.Camera.DirectControlOffsetFactor;
			worldOffset = worldOffset.RotateAroundOrigin(Sim.Camera.Rotation);
		}
		else
		{
			worldOffset = Halfling.Geometry.Vector2.Zero;
		}
	}

	/// <summary>
	/// Cancels all direct control commands for all of the player's ships.
	/// </summary>
	private void CancelAllDirectControlCommands()
	{
		MPMultiInput mpInput = new MPMultiInput();
		foreach (Ship ship in Sim.Ships.LocalPlayerShips.Where((Ship s) => s.Commands.CanExecuteCommandsFromLocalPlayer))
		{
			if (ship.Commands.CurDisplayedCommand is DirectControlCommand dcc && dcc.UniqueID.PlayerID == Game.NetManager.LocalPlayerID)
			{
				mpInput.SubInputs.Add(MPRemoveCommandInput.ClearCommands(ship, autoCancelSalvageJobs: true));
			}
		}
		Game.NetManager.EnqueueInput(mpInput);
	}

	/// <summary>
	/// Handles any hotkeys that should be checked while in direct control mode.
	/// </summary>
	private static void OnHandleHotkeys(object? sender, InputEventArgs inputEventArgs)
	{
		if (Inputs.Game.DirectControlToggleWeapons.WasPressed)
		{
			Settings.DirectControlEnableWeapons = !Settings.DirectControlEnableWeapons;
		}
		if (Inputs.Game.DirectControlToggleFaceCursor.WasPressed)
		{
			Settings.DirectControlAutoFaceCursor = !Settings.DirectControlAutoFaceCursor;
		}
	}
}
