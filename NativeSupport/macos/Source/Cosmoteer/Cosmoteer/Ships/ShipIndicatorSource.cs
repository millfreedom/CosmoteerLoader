using System;
using System.Linq;
using System.Runtime.CompilerServices;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Input;
using Cosmoteer.Modes.Career.Missions;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Ships.Special;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Components.Input;
using Halfling.Timing;

namespace Cosmoteer.Ships;

/// <summary>
/// Implements ObjectIndicatorSource for ships.
/// </summary>
internal class ShipIndicatorSource : ObjectIndicatorSource
{
	private float _alpha;

	/// <summary>
	/// Gets the ship represented by this indicator.
	/// </summary>
	public Ship Ship { get; }

	/// <summary>
	/// Gets the world-relative location at which the indicator should be displayed.
	/// </summary>
	public override Vector2 WorldLocation => Ship.WorldCenter;

	/// <summary>
	/// Gets the world-relative radius of the indicated object. Used for calculating distances to the edge of that radius.
	/// </summary>
	public override float WorldRadius => Ship.WorldBoundingRadius;

	/// <summary>
	/// Returns whether this indicator represents an enemy of the player, which may be used for some features such as determining which sound to play when pinged.
	/// </summary>
	public override bool IsEnemy => Ship.IsEnemiesWithLocalPlayer;

	/// <summary>
	/// Returns whether this indicator suppresses auto slow when the player has it in sight, and approaches another enemy
	/// </summary>
	public override bool SuppressFutureAutoSlow
	{
		get
		{
			if (base.SuppressFutureAutoSlow)
			{
				return Landmark.GetLandmark(Ship) == null;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets the color of the indicator.
	/// </summary>
	public override Color Color
	{
		get
		{
			if (Game == null)
			{
				return Color.Zero;
			}
			if (Game.Gui.GetSelectionState() is LocalFtlJumpState && IsValidFtlDestination())
			{
				return Game.Gui.Rules.FtlPointColor;
			}
			Color c = Ship.SpecialShipIndicator?.IndicatorColor ?? Game.Mode.GetShipIndicatorColor(Ship);
			c.A *= _alpha;
			return c;
		}
	}

	/// <summary>
	/// Gets the rotation of the icon.
	/// </summary>
	public override Direction IconRotation => Ship.SpecialShipIndicator?.IconRotation ?? Direction.Zero;

	/// <summary>
	/// Gets the color of any text displayed on the indicator.
	/// </summary>
	public override Color TextColor => Color.Brighten();

	/// <summary>
	/// Gets whether the indicator should have the default icon.
	/// </summary>
	public override bool HasDefaultIcon
	{
		get
		{
			bool? flag = Ship.SpecialShipIndicator?.ShowDefaultIcon;
			if (!flag.HasValue)
			{
				if (!IsEmptyBlueprints)
				{
					return !Ship.IsWithinSightOfLocalPlayer;
				}
				return true;
			}
			return flag == true;
		}
	}

	/// <summary>
	/// Gets whether the indicator's icon should be rendered using the DrawCustomIcon() method.
	/// </summary>
	public override bool HasCustomIcon => true;

	/// <summary>
	/// Gets a number used to sort the indicators. Higher numbered indicators will appear on top of lower-numbered indicators.
	/// </summary>
	public override int Sort
	{
		get
		{
			if (Game == null)
			{
				return int.MinValue;
			}
			if (Game.Gui.GetSelectionState() is LocalFtlJumpState && IsValidFtlDestination())
			{
				return int.MaxValue;
			}
			if (Ship.IsLocalPlayerShip)
			{
				return 2147483646;
			}
			return (Ship.SpecialShipIndicator?.Sort).GetValueOrDefault();
		}
	}

	/// <summary>
	/// Gets the ID used to tie-break indicator sorting when their main Sort values are equal.
	/// </summary>
	public override ObjectID SortTiebreaker => Ship.UniqueID;

	/// <summary>
	/// Gets whether a pulse should be shown for the indicator.
	/// </summary>
	public override bool ShowPulse
	{
		get
		{
			if (Game.Gui.GetSelectionState() is LocalFtlJumpState)
			{
				return IsValidFtlDestination();
			}
			return Ship.SpecialShipIndicator?.ShowPulse ?? (!Ship.IsWithinSightOfLocalPlayer);
		}
	}

	/// <summary>
	/// Gets whether the indicated object should be shown on the minimap.
	/// </summary>
	public override bool ShowOnMinimap => Ship.ShowOnMinimap;

	/// <summary>
	/// Gets the radius around the indicator's location that should be kept within view on the minimap,
	/// or null if it should not be kept within view.
	/// </summary>
	public override float? MinimapRadius
	{
		get
		{
			if (Ship.SpecialShipIndicator?.IncludeInMinimapBounds ?? true)
			{
				if (Ship.IsLocalPlayerShip)
				{
					return Ship.Sensors.SightRadius;
				}
				return 0f;
			}
			return null;
		}
	}

	/// <summary>
	/// Gets the sprite to use when displaying the object on the minimap.
	/// </summary>
	public override ISprite MinimapSprite
	{
		get
		{
			if (Ship.IsAlliesWithLocalPlayer)
			{
				return GameApp.Rules.Game.GameGui.Minimap.FriendlyPipSprite;
			}
			if (Ship.IsEnemiesWithLocalPlayer)
			{
				return GameApp.Rules.Game.GameGui.Minimap.EnemyPipSprite;
			}
			return GameApp.Rules.Game.GameGui.Minimap.NeutralPipSprite;
		}
	}

	/// <summary>
	/// Gets the color of the minimap sprite.
	/// </summary>
	public override Color MinimapSpriteColor => Ship.SpecialShipIndicator?.IndicatorColor ?? Game.Mode.GetShipIndicatorColor(Ship);

	/// <summary>
	/// Gets the rotation of the minimap sprite.
	/// </summary>
	public override Direction MinimapSpriteRot
	{
		get
		{
			if (Ship.IsAlliesWithLocalPlayer)
			{
				return Ship.Rotation + (float)Ship.FlightDirection;
			}
			return base.MinimapSpriteRot;
		}
	}

	/// <summary>
	/// Gets the command context provided by the indicator, or null if it doesn't provide a command context.
	/// </summary>
	public override CommandContext CommandContext { get; }

	/// <summary>
	/// Gets whether the ship is just blueprints with no physical parts.
	/// </summary>
	public bool IsEmptyBlueprints
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			if (Ship.Parts.Count == 0 && (Ship.BlueprintParts.Count > 0 || !Sim.Mode.AllowCullShip(Ship)) && Ship.IsLocalPlayerShip)
			{
				return !Game.Gui.ShipGui.HasOpenToolbox;
			}
			return false;
		}
	}

	/// <summary>
	/// Creates the ShipIndicatorSource for the specified ship.
	/// </summary>
	public ShipIndicatorSource(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		Ship = ship;
		CommandContext = new CommandContext.ShipContext(ship);
		RefreshActive();
		ship.Components.Add(this);
	}

	/// <summary>
	/// Refreshes the active state of this ShipIndicatorSource.
	/// </summary>
	public void RefreshActive()
	{
		SelfActive = !Ship.IsJunk || Ship.SpecialShipIndicator != null;
	}

	/// <summary>
	/// Returns whether the indicator should be displayed, or null if ShouldShowB() should be called to determine whether the indicator should be displayed.
	/// </summary>
	/// <param name="allowOffScreen">True if the indicator can be shown for off-screen objects.</param>
	/// <param name="isPingable">Whether the indicated object is currently valid to be pinged. A ping will be issued when this changes from false to true.</param>
	public override bool? ShouldShowA(out bool allowOffScreen, out bool isPingable)
	{
		allowOffScreen = false;
		isPingable = false;
		if (Ship.Renderer.IsDoingFtlAnimation)
		{
			return false;
		}
		ISpecialShipIndicator ssi = Ship.SpecialShipIndicator;
		bool? flag = ssi?.IsVisible;
		if (flag.HasValue)
		{
			if (flag != true)
			{
				goto IL_0070;
			}
		}
		else
		{
			if (Ship.IsJunk || !Ship.IsWithinRadarOfLocalPlayer)
			{
				goto IL_0070;
			}
			if (IsEmptyBlueprints && Ship.IsWithinSightOfLocalPlayer)
			{
				allowOffScreen = true;
				_alpha = 1f;
				return true;
			}
			if (!Ship.IsSignificant)
			{
				return false;
			}
		}
		allowOffScreen = (ssi?.AllowOffScreen ?? Ship.IsWithinRadarOfLocalPlayer) || _IsFtlDest();
		isPingable = !Ship.IsJunk && Ship.IsSignificant && !Ship.IsLocalPlayerShip && Ship.IsWithinRadarOfLocalPlayer;
		return null;
		IL_0070:
		return false;
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		bool _IsFtlDest()
		{
			if (Game.Gui.GetSelectionState() is LocalFtlJumpState)
			{
				return IsValidFtlDestination();
			}
			return false;
		}
	}

	/// <summary>
	/// Returns whether the indicator should be displayed. This will only be called if ShouldShowA() returns null.
	/// </summary>
	/// <param name="isCenterOnScreen">True if the center of the indicator is on the screen.</param>
	public override bool ShouldShowB(bool isCenterOnScreen)
	{
		if (isCenterOnScreen && Ship.IsWithinSightOfLocalPlayer)
		{
			float shipRadius = Ship.SpecialShipIndicator?.ShipRadius ?? Ship.WorldBoundingRadius;
			float relativeShipSize = shipRadius / Sim.Camera.UniformScale;
			_alpha = 1f - Mathx.InverseLerp(Game.Gui.Rules.ObjectIndicators.ShipSizeThresholdRange, relativeShipSize);
			if ((Settings.ShowZoomedOutBlips || _IsFtlDest()) && relativeShipSize <= Game.Gui.Rules.ObjectIndicators.ShipSizeThresholdRange.Max && !Game.Gui.ShipGui.HasOpenToolbox)
			{
				return !Ship.IsSelectedBySelectTool;
			}
			return false;
		}
		_alpha = 1f;
		return true;
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		bool _IsFtlDest()
		{
			if (Game.Gui.GetSelectionState() is LocalFtlJumpState)
			{
				return IsValidFtlDestination();
			}
			return false;
		}
	}

	/// <summary>
	/// Outputs the normal, highlighted, and pressed icon sprites for the indicator.
	/// </summary>
	public override void GetIcons(out ISprite normal, out ISprite highlighted, out ISprite pressed)
	{
		ISpecialShipIndicator ssi = Ship.SpecialShipIndicator;
		if (ssi != null && ssi.TryGetIcons(out ISprite n, out ISprite h, out ISprite p))
		{
			normal = n;
			highlighted = h;
			pressed = p;
			return;
		}
		ObjectIndicatorRules rules = GameApp.Rules.Game.GameGui.ObjectIndicators;
		if (Ship.IsAlliesWithLocalPlayer)
		{
			normal = rules.FriendlyShipDotNormalSprite;
			highlighted = rules.FriendlyShipDotHighlightedSprite;
			pressed = rules.FriendlyShipDotPressedSprite;
		}
		else if (Ship.IsEnemiesWithLocalPlayer)
		{
			normal = rules.EnemyShipDotNormalSprite;
			highlighted = rules.EnemyShipDotHighlightedSprite;
			pressed = rules.EnemyShipDotPressedSprite;
		}
		else
		{
			normal = rules.NeutralShipDotNormalSprite;
			highlighted = rules.NeutralShipDotHighlightedSprite;
			pressed = rules.NeutralShipDotPressedSprite;
		}
	}

	/// <summary>
	/// Can be overridden to render a custom icon. The HasCustomIcon property should also be overridden.
	/// </summary>
	public override void DrawCustomIcon(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale, InputState inputState, bool isOffscreen)
	{
		if (Game == null || Sim == null)
		{
			return;
		}
		ISpecialShipIndicator ssi = Ship.SpecialShipIndicator;
		if (ssi != null && ssi.HasSpecialIndicator)
		{
			ssi.DrawSpecialIndicator(pixelRect, uiScreenRect, colorScale, _alpha);
		}
		Color? velocityArrowColor = null;
		if (ssi?.ShowGhost ?? Ship.IsWithinSightOfLocalPlayer)
		{
			Color ghostColor = Color * colorScale;
			switch (inputState)
			{
			case InputState.Normal:
			case InputState.Disabled:
			case InputState.Inactive:
			case InputState.InactiveDisabled:
				ghostColor *= Game.Gui.Rules.ObjectIndicators.ShipGhostNormalColorFactor;
				break;
			case InputState.Highlighted:
				ghostColor *= Game.Gui.Rules.ObjectIndicators.ShipGhostHighlightedColorFactor;
				velocityArrowColor = ghostColor;
				break;
			case InputState.Pressed:
				ghostColor *= Game.Gui.Rules.ObjectIndicators.ShipGhostPressedColorFactor;
				velocityArrowColor = ghostColor;
				break;
			default:
				throw new Exception("Unexpected input state.");
			}
			IntVector2 resolution = pixelRect.Size;
			resolution.X = Mathx.MultipleFloor(resolution.X, 2);
			resolution.Y = Mathx.MultipleFloor(resolution.Y, 2);
			Ship.Renderer.DrawIcon(ShipIconType.Indicator, resolution, uiScreenRect, Ship.Rotation - (float)Sim.Camera.Rotation, ghostColor);
		}
		ISelectionState? selectionState = Game.Gui.GetSelectionState();
		if (selectionState == null || !selectionState.DisableSelectionOverlays)
		{
			float shipRadius = Ship.GetWorldBoundingRadius(Mathx.Lerp(1.5f, 2f, _alpha));
			float scale = shipRadius / Mathx.Max(Ship.WorldBoundingRadius, 2f);
			float radius = uiScreenRect.Width * scale * 0.5f;
			Circle circle = new Circle(uiScreenRect.Center, radius);
			float thicknessScale = 1f / GameApp.Rules.Simulation.Camera.PixelOrthographicFactor;
			if (Sim.PlayerInput.IsShipSelected(Ship))
			{
				Color selectionColor = (Ship.Commands.CanExecuteCommandsFromLocalPlayer ? Settings.GetCurrentPlayerColor() : Settings.GetCurrentNeutralColor());
				selectionColor *= colorScale;
				Time selectedTime = Sim.PlayerInput.GetShipSelectedTime(Ship).Value;
				float t = Mathx.InverseLerp(selectedTime, selectedTime + Sim.Rules.SimGui.SelectedShipCircleTweenTime, App.Clock.Time);
				selectionColor = Color.Lerp(selectionColor * Sim.Rules.SimGui.SelectedShipCircleTweenFromColor, in selectionColor, t);
				velocityArrowColor = selectionColor;
				CircleRenderer cr = (Ship.IsHiddenToSight.HasValue ? Sim.Rules.SimGui.HiddenSelectedShipCircle : Sim.Rules.SimGui.SelectedShipCircle);
				cr.Draw(circle, thicknessScale, selectionColor);
			}
			else if (Settings.VelocityIndicatorDisplayMode == VelocityIndicatorDisplayMode.All && !isOffscreen)
			{
				velocityArrowColor = (Ship.Commands.CanExecuteCommandsFromLocalPlayer ? Settings.GetCurrentPlayerColor() : Settings.GetCurrentNeutralColor());
			}
			if (velocityArrowColor.HasValue && !isOffscreen)
			{
				float velocityArrowScale = Mathx.Min(Sim.Viewport.TransformScreenShapeToWorld((Rect)pixelRect).Size.X / Ship.WorldBoundingRadius, 1f);
				Sim.Overlays.ShipInfoOverlayRenderer.UpdateSmoothedVelocities(Ship, App.Clock.DeltaTime);
				Sim.Overlays.ShipInfoOverlayRenderer.DrawVelocitiesSmoothed(Ship, velocityArrowColor.Value, circle, ShipInfoOverlayRenderer.ShipDisplayCategory.Selected, thicknessScale, velocityArrowScale, screenSpace: true);
			}
		}
		MissionAssociation association = Ship.GetMissionAssociation(out Mission _);
		ISprite sprite;
		switch (association)
		{
		default:
			sprite = GameApp.Rules.CareerMode.Gui.Missions.UntrackedMissionLandmarkIcon;
			break;
		case MissionAssociation.Tracked:
			sprite = GameApp.Rules.CareerMode.Gui.Missions.TrackedMissionLandmarkIcon;
			break;
		case MissionAssociation.None:
			return;
		}
		ISprite sprite2 = sprite;
		Vector2 offset = ((association == MissionAssociation.Tracked) ? GameApp.Rules.CareerMode.Gui.Missions.TrackedMissionLandmarkIconOffset : GameApp.Rules.CareerMode.Gui.Missions.UntrackedMissionLandmarkIconOffset);
		App.Graphics.SetToMaterial(sprite2);
		Rect r = Rect.CenteredOn(uiScreenRect.Center + offset, sprite2.Size);
		Color c = sprite2.VertexColor * colorScale;
		c.A *= Color.A;
		App.Graphics.Draw<Quad>(new Quad(r, c, sprite2.UVRect));
	}

	/// <summary>
	/// Returns the text to display when hovering the mouse cursor over the indicator.
	/// </summary>
	public override string GetMouseoverText()
	{
		Color? overrideColor = null;
		if (Game.Gui.GetSelectionState() is LocalFtlJumpState && IsValidFtlDestination())
		{
			overrideColor = Game.Gui.Rules.FtlPointColor;
		}
		string text = Sim.Mode.GetShipMouseOverText(Ship, overrideColor);
		string prepend = GetNonMouseoverText();
		if (prepend != null)
		{
			return prepend + "\n" + text;
		}
		return text;
	}

	/// <summary>
	/// Returns the text to display when NOT hovering the mouse cursor over the indicator.
	/// </summary>
	public override string? GetNonMouseoverText()
	{
		if (Game.Gui.GetSelectionState() is LocalFtlJumpState state && IsValidFtlDestination())
		{
			int cost = Sim.GetTotalFtlJumpFuelCost(state.GetJumpingShips(Ship.DetWorldCenter), Ship, out var canAfford);
			return cost.ToXmlFuelCostString(canAfford);
		}
		return base.GetNonMouseoverText();
	}

	/// <summary>
	/// Will be called when the indicator is left-clicked.
	/// </summary>
	public override void OnClicked()
	{
		if ((bool)Inputs.View.FocusCursorMode || Sim.PlayerInput.GetSingleSelectedShip() == Ship || !Ship.IsSelectable)
		{
			Sim.Camera.ViewController.FocusOn(Ship, Inputs.Game.AppendSelection, playSound: true, cancelOnArrival: false, setFrameOfReference: true, setFrameOfRotation: false, zeroFRRotation: false, clearFrameOfReference: false, clearFrameOfRotation: true);
			return;
		}
		if (!Inputs.Game.AppendSelection)
		{
			Sim.PlayerInput.ClearSelectedShips();
		}
		if ((bool)Inputs.Game.AppendSelection && Sim.PlayerInput.IsShipSelected(Ship))
		{
			Sim.PlayerInput.DeselectShip(Ship);
		}
		else
		{
			Sim.PlayerInput.SelectShip(Ship);
		}
		App.Audio.Play(Sim.Rules.SimGui.ShipSelectSound, AudioGroups.Interface);
	}

	/// <summary>
	/// Will be called when the indicator is focused.
	/// </summary>
	public override void OnFocusClicked()
	{
		Sim.Camera.ViewController.FocusOn(Ship, append: false, playSound: true, cancelOnArrival: false, setFrameOfReference: true, Inputs.View.FocusCursorMode, zeroFRRotation: true, clearFrameOfReference: false, clearFrameOfRotation: true);
	}

	/// <summary>
	/// Returns whether the ship is a valid FTL local-jump destination.
	/// </summary>
	public virtual bool IsValidFtlDestination()
	{
		if (Game == null)
		{
			return false;
		}
		if (Ship.IsUsableFtlPointForLocalPlayer)
		{
			return Sim.PlayerInput.SelectedCommandExecutableShips.Any((Ship s) => s.Ftl.HasFtlDrives && s != Ship && s.DetWorldBoundingCircle.DistanceTo(Ship.DetWorldCenter) >= s.Rules.LocalJumpMinDistance);
		}
		return false;
	}
}
