using System;
using System.Linq;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Weapons;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Cameras;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Animation;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Windows;
using Halfling.Gui.Triggers.TweenTriggers;
using Halfling.Logging;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// Displays a picture-in-picture view of a particular ship.
/// </summary>
internal class Miniview : SimpleBox, IViewControllerScene
{
	/// <summary>
	/// The scene node holding the miniview's camera and view controller.
	/// </summary>
	private class MiniviewCameraNode : SceneNode
	{
		/// <summary>
		/// Gets the miniview's camera component.
		/// </summary>
		public SceneCamera Camera { get; }

		/// <summary>
		/// Gets the view controller that controls the camera's view.
		/// </summary>
		public MiniviewViewController ViewController { get; }

		/// <summary>
		/// Creates a new MiniviewCameraNode.
		/// </summary>
		public MiniviewCameraNode(Miniview miniview)
		{
			Camera = new SceneCamera();
			Components.Add(Camera);
			Components.Add(ViewController = new MiniviewViewController(miniview));
		}
	}

	/// <summary>
	/// The miniview's view controller implementation.
	/// </summary>
	private class MiniviewViewController : BaseViewController
	{
		private readonly Miniview _miniview;

		private IntVector2? _middleClickStartScreenLoc;

		private Vector2? _prevFRMouseLoc;

		/// <summary>
		/// Creates a new MiniviewViewController.
		/// </summary>
		public MiniviewViewController(Miniview miniview)
			: base(miniview, GameApp.Rules.Simulation.Camera)
		{
			_miniview = miniview;
			InputBucket = 1;
		}

		/// <summary>
		/// Handles user input. By overriding this method, this component will be automatically inserted into the
		/// SceneRoot's Inputables collection.
		/// </summary>
		protected override void Input(Vector2 worldMouseLoc, SceneViewport viewport, SceneRoot root)
		{
			if (_miniview.IsMouseOver || _middleClickStartScreenLoc.HasValue)
			{
				ZoomByMouseWheel();
				FocusWithMiddleMouseButton();
				PanByMouseDrag();
			}
		}

		/// <summary>
		/// Allows the player to zoom the miniview using the mouse wheel.
		/// </summary>
		private void ZoomByMouseWheel()
		{
			if (Settings.EnableMouseWheelZoom)
			{
				float wheelVel = Inputs.View.UIWheelZoom;
				if (!wheelVel.Equals(0f))
				{
					FRTargetZoomScale *= Mathx.Pow(Settings.MouseWheelZoomSpeed.Squared(), -Mathx.Sign(wheelVel));
					FRTargetZoomScale = Mathx.Clamp(FRTargetZoomScale, FRMinZoomScale, FRMaxZoomScale);
					_miniview._hasModifiedView = true;
				}
			}
		}

		/// <summary>
		/// Allows the player to focus on a ship, part, or point in space by clicking on it with the middle mouse button.
		/// </summary>
		private void FocusWithMiddleMouseButton()
		{
			if (Inputs.General.UIFocusClick.WasPressed)
			{
				_middleClickStartScreenLoc = App.Mouse.Location;
				_miniview._hasModifiedView = true;
			}
			else if (Inputs.General.UIFocusClick.WasReleased && !HasMiddleDragged())
			{
				Vector2 worldMouseLoc = _miniview._viewport.TransformScreenPointToWorld(App.Mouse.Location);
				Part part = _miniview._trackedShip?.Parts.GetPartUnderWorldPoint(worldMouseLoc);
				if (part != null)
				{
					FocusOn(part, Inputs.Game.AppendSelection, playSound: true);
				}
				_middleClickStartScreenLoc = null;
			}
			else if (!Inputs.General.UIFocusClick)
			{
				_middleClickStartScreenLoc = null;
			}
		}

		/// <summary>
		/// Allows the player to pan the view by dragging the mouse.
		/// </summary>
		private void PanByMouseDrag()
		{
			if ((bool)Inputs.General.UIFocusClick && HasMiddleDragged())
			{
				if (_prevFRMouseLoc.HasValue)
				{
					ClearFocus();
					Vector2 frMouseLoc = TransformWorldPointToFrame(_scene.Viewport.TransformScreenPointToWorld(App.Mouse.Location));
					Vector2 delta = _prevFRMouseLoc.Value - frMouseLoc;
					FRLocation += delta;
				}
				Vector2 newFRMouseLoc = TransformWorldPointToFrame(_scene.Viewport.TransformScreenPointToWorld(App.Mouse.Location));
				_prevFRMouseLoc = newFRMouseLoc;
			}
			else
			{
				_prevFRMouseLoc = null;
			}
		}

		/// <summary>
		/// Returns whether the miniview has been dragged via the middle mouse cursor.
		/// </summary>
		private bool HasMiddleDragged()
		{
			if (!_middleClickStartScreenLoc.HasValue)
			{
				return false;
			}
			float sqrDist = ((Vector2)_middleClickStartScreenLoc.Value).DistanceSquaredTo((Vector2)App.Mouse.Location);
			return sqrDist > (4f * GuiRoot.GlobalUIScale).Squared();
		}

		/// <summary>
		/// Returns the frame-relative point around which the view will zoom in and out.
		/// </summary>
		protected override Vector2 GetFRZoomLocation()
		{
			if (FocusTargets.Count == 0 && Settings.MouseWheelZoomAtCursor)
			{
				Vector2 worldLoc = _miniview.WorldMouseLoc;
				return TransformWorldPointToFrame(worldLoc);
			}
			return base.GetFRZoomLocation();
		}

		/// <summary>
		/// Returns whether the current frame of reference is allowed to be broken.
		/// </summary>
		protected override bool AllowBreakFrameOfReference()
		{
			return false;
		}

		/// <summary>
		/// Returns whether the current frame of rotation is allowed to be broken.
		/// </summary>
		protected override bool AllowBreakFrameOfRotation()
		{
			return false;
		}
	}

	private const float DEFAULT_SIZE = 250f;

	private const float MIN_SIZE = 250f;

	private const float MAX_SIZE = 750f;

	private readonly MiniviewCameraNode _camNode;

	private readonly SceneViewport _viewport;

	private readonly SceneViewportWidget _viewportWidget;

	private readonly Label _shipName;

	private Ship? _trackedShip;

	private Time _stickyTimeRemaining;

	private bool _hasModifiedView;

	/// <summary>
	/// Gets the GameRoot that owns this miniview.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the current game simulation.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Gets the ship that the miniview is tracking, or null if it is not tracking a ship.
	/// </summary>
	public Ship? TrackedShip
	{
		get
		{
			if (_trackedShip == null || !_trackedShip.ExistsInSim(Sim))
			{
				return null;
			}
			return _trackedShip;
		}
	}

	/// <summary>
	/// Gets the SceneCamera that renders the miniview.
	/// </summary>
	public SceneCamera Camera => _camNode.Camera;

	/// <summary>
	/// Gets the current scale of the miniview camera, or null if the miniview isn't being displayed..
	/// </summary>
	public float? CameraScale
	{
		get
		{
			if (!SelfActive)
			{
				return null;
			}
			return _camNode.WorldUniformScale;
		}
	}

	/// <summary>
	/// Gets the current rotation of the miniview camera.
	/// </summary>
	public Direction CameraRotation => _camNode.WorldRotation;

	/// <summary>
	/// Gets the world-relative mouse location from the miniview's frame of reference.
	/// </summary>
	public Vector2 WorldMouseLoc => _viewport.TransformScreenPointToWorld((Vector2)App.Mouse.Location - Root.TransformToPixels(_viewportWidget.ScreenRect.Location));

	Vector2 IViewControllerScene.WorldMouseLoc => Sim.WorldMouseLoc;

	SceneViewport IViewControllerScene.Viewport => _viewport;

	float IViewControllerScene.ZoomSoundVolume => 1f - Game.MapDisplayFactor;

	/// <summary>
	/// Creates the Miniview.
	/// </summary>
	public Miniview(GameRoot game, GameGui gui)
		: base(WidgetRules.Instance.MaskedSimpleBox)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		Game = game;
		float size = Mathx.Clamp(Settings.MiniviewSize ?? 250f, 250f, 750f);
		Size = new Vector2(size, size);
		X = 0f - Size.X;
		Y = 0f;
		AnchorRect = AnchorPresets.TopRight;
		NineSlice.Flags = NineSliceFlags.Left | NineSliceFlags.Bottom | NineSliceFlags.Center;
		SelfActive = false;
		InputBlockMode = InputBlockMode.Always;
		gui.IndicatorBlockers.Add(this);
		_camNode = new MiniviewCameraNode(this);
		_camNode.SelfActive = false;
		SceneCamera camera = _camNode.Camera;
		_viewport = new SceneViewport(null, camera);
		_viewport.RenderMask = 4294966763u;
		_viewport.ClearColor = null;
		_viewport.ClearDepth = null;
		_viewport.ClearStencil = null;
		_viewport.AspectMode = AspectMode.AdjustY;
		_viewport.ForcePixelOrthographicLens = true;
		_viewport.PixelOrthographicFactor = GameApp.Rules.Simulation.Camera.PixelOrthographicFactor / GuiRoot.GlobalUIScale;
		_viewport.BeforeDraw += OnBeforeViewportDraw;
		_viewport.AfterDraw += OnAfterViewportDraw;
		_viewportWidget = new SceneViewportWidget(_viewport);
		_viewportWidget.NineSlice.Flags = NineSliceFlags.None;
		_viewportWidget.AnchorRect = AnchorPresets.Fill;
		_viewportWidget.ViewportController.EnableViewportInput = false;
		_viewportWidget.ViewportController.UseRenderTarget = true;
		_viewportWidget.ViewportController.RenderTargetDepthStencil = true;
		AddChild(_viewportWidget);
		AddChild(new StaticWidget(WidgetRules.Instance.BoxInnerShadow));
		_shipName = new Label();
		_shipName.AnchorRect = AnchorPresets.Fill;
		_shipName.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_shipName.TextRenderer.VAlignment = VAlignment.Bottom;
		_shipName.TextRenderer.HAlignment = HAlignment.Center;
		_shipName.TextRenderer.Padding = new Borders(4f);
		_shipName.TextRenderer.OversizeMode = OversizeMode.Wrap;
		AddChild(_shipName);
		Image resizer = new Image(WidgetRules.Instance.ResizerTRBLIcon);
		resizer.NineSlice.Flags = NineSliceFlags.None;
		resizer.AnchorRect = AnchorPresets.BottomLeft;
		resizer.Rect = new Rect(5f, -29f, 24f, 24f);
		resizer.ToolTips.TextProvider = Strings.KeyString("Hud/MiniviewResizerTip");
		AddChild(resizer);
		WidgetResizeController resizeController = new WidgetResizeController(resizer, new PaddedRectProvider(resizer, new Borders(resizer.Width, 0f, 0f, resizer.Height)));
		resizeController.AllowedEdges = Edges.Left | Edges.Bottom;
		resizeController.MinSize = new Vector2(250f, 250f);
		resizeController.MaxSize = new Vector2(750f, 750f);
		resizeController.BoundsProvider = gui.ScaledBoundsProvider;
		resizeController.ForceAspectRatio = Width / Height;
		resizeController.ResizeTarget = this;
		resizeController.ResizeBottomLeftCursor = WindowBox.Default.ResizeController.ResizeBottomLeftCursor;
		resizeController.EdgeDragEnded += delegate
		{
			Settings.MiniviewSize = resizeController.ResizeTarget.Width;
		};
		resizer.Components.Add(resizeController);
		resizer.RenderSettings.ColorScale = Color.TransparentWhite;
		Triggers.Add(new WidgetMouseOverTweenTrigger((Widget widget, InfluencerWeightFunc weightFunc) =>
		{
			resizer.Animator.AddActiveInfluencer(new ColorInfluencer(Color.White, weightFunc));
		})
		{
			InTime = 0.1f,
			OutTime = 0.1f
		});
		game.SwitchingSimulation += OnSwitchingSimulation;
		game.SwitchedSimulation += OnSwitchedSimulation;
		_viewportWidget.ConfigureAltClick(Inputs.General.UIClick, OnFocusClicked);
		Activated += OnActivated;
		Deactivated += OnDeactivated;
		MouseEntered += OnMouseInside;
		MouseStayed += OnMouseInside;
		BeforeFrameDraw += OnUpdateMiniview;
	}

	/// <summary>
	/// Returns the world-relative viewing rect of the miniview.
	/// </summary>
	public RotRect GetWorldViewRect()
	{
		return _viewport.GetWorldViewRect();
	}

	/// <summary>
	/// Returns the part in the miniview that is currently under the mouse cursor.
	/// </summary>
	public Part? GetPartUnderCursor()
	{
		if (_trackedShip == null || !_trackedShip.ExistsInSim(Sim))
		{
			return null;
		}
		Part part = _trackedShip?.Parts.GetPartUnderWorldPoint(WorldMouseLoc);
		if (part != null)
		{
			RotRect rr = RotRect.CenteredOn(part.WorldCenter, part.WorldSize, part.Ship.Rotation);
			if (!Sim.Ships.LocalPlayerSightCirclesIntersectWith(rr, deterministic: true))
			{
				return null;
			}
		}
		return part;
	}

	Vector2 IViewControllerScene.ClampWorldViewLoc(Vector2 worldLoc)
	{
		if (_trackedShip != null && _trackedShip.Parts.Count > 0)
		{
			worldLoc = _trackedShip.WorldBoundingCircle.ClampPoint(in worldLoc);
		}
		return worldLoc;
	}

	/// <summary>
	/// Causes the miniview to track the selected ship.
	/// </summary>
	private void SetTrackedShip(Ship? ship)
	{
		if (!_viewport.Region.HasValue || _viewport.Region.Value.Size == IntVector2.Zero)
		{
			return;
		}
		bool newShip = ship != _trackedShip;
		if (newShip)
		{
			_hasModifiedView = false;
			_trackedShip = ship;
		}
		if (ship != null)
		{
			_shipName.Text = ship.Metadata.PlainShipName;
			_shipName.TextRenderer.Color = ship.GetAllegianceColor();
			_camNode.ViewController.SetFrameOfReference(ship, keepWorldLocation: false);
			if (Settings.MiniviewLockRotation)
			{
				_camNode.ViewController.SetFrameOfRotation(ship, keepWorldRotation: false, resetTargetRotation: true);
				_camNode.ViewController.FRRotation = ship.FlightDirection + Angle.Ninety;
				_camNode.ViewController.FRTargetRotation = _camNode.ViewController.FRRotation;
			}
			else
			{
				_camNode.ViewController.SetFrameOfRotation(Sim.Camera, keepWorldRotation: false, resetTargetRotation: true);
				_camNode.ViewController.FRRotation = Direction.Zero;
				_camNode.ViewController.FRTargetRotation = Direction.Zero;
			}
			if (!_hasModifiedView)
			{
				_camNode.ViewController.FocusOn(ship);
				if (newShip)
				{
					_camNode.ViewController.FRLocation = ship.LocalCenter;
				}
				float size = ship.GetWorldBoundingRadius(1f) * 2f;
				_viewport.UpdateCameraLens();
				RotRect worldViewRect = _viewport.GetWorldViewRect();
				try
				{
					float newScale = Mathx.Max(size / (worldViewRect.Size.Y / _camNode.WorldUniformScale), size / (worldViewRect.Size.X / _camNode.WorldUniformScale));
					_camNode.ViewController.FRTargetZoomScale = _camNode.ViewController.TransformWorldScaleToFrame(newScale);
				}
				catch
				{
					Logger.Log("size: " + size);
					Logger.Log("worldViewRect: " + worldViewRect);
					Logger.Log("_camNode.WorldUniformScale" + _camNode.WorldUniformScale);
					throw;
				}
				if (newShip)
				{
					_camNode.ViewController.FRZoomScale = _camNode.ViewController.FRTargetZoomScale;
				}
			}
		}
		else
		{
			_camNode.ViewController.SetFrameOfReference(null);
			_camNode.ViewController.SetFrameOfRotation(null);
			_camNode.ViewController.ClearFocus();
			_shipName.Text = "";
		}
	}

	/// <summary>
	/// Called to update the appearance and tracked ship of the miniview.
	/// </summary>
	private void OnUpdateMiniview(object? sender, EventArgs e)
	{
		if (Game.MapDisplayFactor > 0f || Game.Gui.ShipGui.HasOpenToolbox)
		{
			SelfActive = false;
			SetTrackedShip(null);
			return;
		}
		Ship playerShip = Sim.PlayerInput.GetSingleSelectedShip();
		if (IsInCombat())
		{
			Ship targetShip = GetTargetShip();
			if (targetShip != null && !targetShip.IsWithinSightOfLocalPlayer)
			{
				targetShip = null;
			}
			_stickyTimeRemaining = 0f;
			switch (Settings.MiniviewInCombatMode)
			{
			case MiniviewCombatMode.ShowPlayer:
				_stickyTimeRemaining = 0f;
				if (playerShip != null)
				{
					SelfActive = true;
					SetTrackedShip(playerShip);
					return;
				}
				break;
			case MiniviewCombatMode.ShowEnemy:
				if (targetShip != null)
				{
					SelfActive = true;
					SetTrackedShip(targetShip);
					_stickyTimeRemaining = 2f;
					return;
				}
				break;
			case MiniviewCombatMode.Auto:
				if (playerShip != null && !CanSeeShipInMainView(playerShip))
				{
					SelfActive = true;
					SetTrackedShip(playerShip);
					return;
				}
				if (targetShip != null && !CanSeeShipInMainView(targetShip))
				{
					SelfActive = true;
					SetTrackedShip(targetShip);
					_stickyTimeRemaining = 2f;
					return;
				}
				break;
			default:
				throw new ArgumentOutOfRangeException();
			case MiniviewCombatMode.DontShow:
				break;
			}
		}
		else
		{
			switch (Settings.MiniviewNotInCombatMode)
			{
			case MiniviewNonCombatMode.ShowPlayer:
				if (playerShip != null)
				{
					SelfActive = true;
					SetTrackedShip(playerShip);
					_stickyTimeRemaining = 0f;
					return;
				}
				break;
			case MiniviewNonCombatMode.Auto:
				if (playerShip != null && !CanSeeShipInMainView(playerShip))
				{
					SelfActive = true;
					SetTrackedShip(playerShip);
					_stickyTimeRemaining = 0f;
					return;
				}
				break;
			default:
				throw new ArgumentOutOfRangeException();
			case MiniviewNonCombatMode.DontShow:
				break;
			}
		}
		if (_stickyTimeRemaining <= 0f)
		{
			SelfActive = false;
			SetTrackedShip(null);
		}
		else
		{
			_stickyTimeRemaining -= App.Clock.DeltaTime;
		}
	}

	/// <summary>
	/// Returns whether any of the selected ships are in combat.
	/// </summary>
	private bool IsInCombat()
	{
		return Sim.PlayerInput.SelectedShips.Any((Ship s) => s.Commands.IsCommandableByLocalPlayer && s.Commands.CurDisplayedCommand is IAttackCommand attackCommand && attackCommand.Target != null);
	}

	/// <summary>
	/// Returns the ship that is the target of all of the selected ships, or null if they do not share a single target.
	/// </summary>
	private Ship? GetTargetShip()
	{
		Ship target = null;
		foreach (Ship ship in Sim.PlayerInput.SelectedShips)
		{
			if (ship.Commands.CurDisplayedCommand is IAttackCommand atkCmd)
			{
				if (atkCmd.Target == null)
				{
					return null;
				}
				if (target != null && atkCmd.Target != target)
				{
					return null;
				}
				if (atkCmd.Target.Sim != Sim)
				{
					return null;
				}
				if (!atkCmd.Target.IsWithinSightOfLocalPlayer)
				{
					return null;
				}
				target = atkCmd.Target;
			}
		}
		return target;
	}

	/// <summary>
	/// Returns whether the specified ship can be seen in the main view.
	/// </summary>
	private bool CanSeeShipInMainView(Ship ship)
	{
		if (!Game.Gui.HasIndicatorFor(ship.IndicatorSource))
		{
			return Sim.WorldViewRect.IntersectsWith(ship.WorldBoundingCircle);
		}
		return false;
	}

	/// <summary>
	/// Called when the miniview is activated.
	/// </summary>
	private void OnActivated(object? sender, EventArgs e)
	{
		_camNode.SelfActive = true;
	}

	/// <summary>
	/// Called when the miniview is deactivated.
	/// </summary>
	private void OnDeactivated(object? sender, EventArgs e)
	{
		_camNode.SelfActive = false;
	}

	/// <summary>
	/// Called when the game simulation is about to be switched.
	/// </summary>
	private void OnSwitchingSimulation(object? sender, EventArgs e)
	{
		_camNode.Parent = null;
	}

	/// <summary>
	/// Called when the game simulation has been switched.
	/// </summary>
	private void OnSwitchedSimulation(object? sender, EventArgs e)
	{
		_camNode.Parent = Sim;
	}

	/// <summary>
	/// Called right before the miniview viewport is rendered.
	/// </summary>
	private void OnBeforeViewportDraw(object? sender, DrawEventArgs e)
	{
		Sim.Rendering.IsRenderingMiniview = true;
		_viewport.PixelOrthographicFactor = GameApp.Rules.Simulation.Camera.PixelOrthographicFactor / GuiRoot.GlobalUIScale;
		App.Graphics.SetMatrix(ShaderConstantIDs.CamRotMatrix, Matrix.RotationZ(CameraRotation));
	}

	/// <summary>
	/// Called right after the miniview viewport is rendered.
	/// </summary>
	private void OnAfterViewportDraw(object? sender, DrawEventArgs e)
	{
		DrawMiniviewOverlays();
		Sim.Rendering.IsRenderingMiniview = false;
	}

	/// <summary>
	/// Draws any miniview-specific overlays.
	/// </summary>
	private void DrawMiniviewOverlays()
	{
		if (!IsMouseOver)
		{
			return;
		}
		ISelectionState selectionState = Game.Gui.GetSelectionState();
		if (selectionState != null && !selectionState.AllowStandardMiniviewInteraction)
		{
			selectionState.DrawMiniviewOverlay();
			return;
		}
		Part partTarget = GetPartUnderCursor();
		if (partTarget != null && Sim.PlayerInput.SelectedShips.Any((Ship s) => s.Commands.CanExecuteCommandsFromLocalPlayer && s.Weapons.GetShipWideTargetableWeapons(confirmed: false).Any() && (s.Commands.IsAttackingDisplayed(partTarget.Ship) || s.IsEnemiesWith(partTarget.Ship))))
		{
			Rect r = Rect.CenteredOn(partTarget.WorldCenter, partTarget.WorldSize);
			GameApp.Rules.Commands.WeaponTarget.TentativeTargetNineSlice.Draw(r, partTarget.Ship.Rotation, Settings.GetCurrentEnemyColor(), partTarget.Ship.UniformScale);
			Sim.Overlays.DrawStatusBarsFor(partTarget, drawControlGroups: false, drawProgressBars: true, _viewport);
			Game.Cursor = Game.Gui.Rules.TargetCursor;
			if (Settings.PartToolTips)
			{
				Game.Gui.SetGameObjectForToolTip(partTarget, _viewport, _viewportWidget.ScreenRect.Location);
			}
		}
	}

	/// <summary>
	/// Called every frame while the mouse is inside the miniview.
	/// </summary>
	private void OnMouseInside(object? sender, EventArgs e)
	{
		ISelectionState selectionState = Game.Gui.GetSelectionState();
		if (selectionState != null && !selectionState.AllowStandardMiniviewInteraction)
		{
			selectionState.InputMiniview();
		}
		else
		{
			if (!Inputs.Game.Command.WasReleased)
			{
				return;
			}
			Part partTarget = GetPartUnderCursor();
			if (partTarget == null)
			{
				return;
			}
			using TempList<Weapon> selectedWeapons = TempList<Weapon>.Alloc();
			if (Sim.PlayerInput.SelectedParts.Count > 0)
			{
				foreach (Part part in Sim.PlayerInput.SelectedParts)
				{
					foreach (Weapon w in Weapon.GetAllOnPart(part))
					{
						if (w.Rules.CanBeGivenExplicitTarget)
						{
							selectedWeapons.Add(w);
						}
					}
				}
			}
			else
			{
				foreach (Ship ship in Sim.PlayerInput.SelectedShips)
				{
					foreach (Weapon w2 in ship.Weapons.GetShipWideTargetableWeapons(confirmed: false))
					{
						if (!w2.Rules.IsShipWideExplicitTargetingSuppressed(w2.Ship, partTarget))
						{
							selectedWeapons.Add(w2);
						}
					}
				}
			}
			if (selectedWeapons.Count <= 0)
			{
				return;
			}
			if ((bool)Inputs.Game.AppendSelection && selectedWeapons.All((Weapon weapon) => weapon.ExplicitTargets.HasTarget(partTarget, requireValid: false)))
			{
				MPRemoveTargetsInput mpInput = new MPRemoveTargetsInput();
				foreach (Weapon w3 in selectedWeapons)
				{
					WeaponTarget wt = w3.ExplicitTargets.GetWeaponTarget(partTarget, requireValid: false);
					mpInput.Targets.Add((w3, wt.UniqueID));
				}
				Game.NetManager.EnqueueInput(mpInput);
				return;
			}
			MPEnqueueTargetsInput mpInput2 = new MPEnqueueTargetsInput(Inputs.Game.AppendSelection, playLocalSound: true);
			foreach (Weapon w4 in selectedWeapons)
			{
				if (w4.Ship.Commands.IsAttackingDisplayed(partTarget.Ship) || w4.Ship.IsEnemiesWith(partTarget.Ship))
				{
					WeaponTarget wt2 = new WeaponTarget(w4, partTarget, w4.Ship.Weapons.AllocLocalTargetID());
					mpInput2.Targets.Add((w4, wt2));
				}
			}
			Game.NetManager.EnqueueInput(mpInput2);
		}
	}

	/// <summary>
	/// Called when the miniview is clicked to focus the main view on the tracked ship.
	/// </summary>
	private void OnFocusClicked(object? sender, EventArgs e)
	{
		if (_trackedShip != null)
		{
			ISelectionState selectionState = Game.Gui.GetSelectionState();
			if (selectionState == null || !selectionState.DisableMiniviewClickToFocus)
			{
				Sim.Camera.ViewController.FocusOn(_trackedShip, Inputs.Game.AppendSelection, playSound: true, cancelOnArrival: false, setFrameOfReference: true, Inputs.View.FocusCursorMode, zeroFRRotation: true, clearFrameOfReference: false, clearFrameOfRotation: true);
			}
		}
	}
}
