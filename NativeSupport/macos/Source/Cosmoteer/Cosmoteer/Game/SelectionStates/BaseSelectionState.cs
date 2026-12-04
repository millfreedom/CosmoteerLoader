using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using Cosmoteer.Data;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Modes;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Blueprints.Graphics;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Resources;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Pooling;

namespace Cosmoteer.Game.SelectionStates;

/// <summary>
/// A common base class for classes implementing ISelectionState.
/// </summary>
internal abstract class BaseSelectionState : ISelectionState
{
	private static readonly HashSet<CommonBaseDoor> s_flashingDoors = new HashSet<CommonBaseDoor>();

	private static readonly TextRenderer s_textRenderer = new TextRenderer("", IntRect.Zero, PerformanceMode.Dynamic)
	{
		Font = WidgetRules.Instance.ShadowFont,
		Color = WidgetRules.Instance.Label.TextRenderer.Color,
		OversizeMode = OversizeMode.None,
		FontSize = 16,
		XmlFormatting = true,
		UseOrthographicTransforms = true
	};

	/// <summary>
	/// Gets the GameRoot that owns this BaseSelectionState.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the current game simulation.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Gets the galaxy map.
	/// </summary>
	public MapRoot Map => Game.Map;

	/// <summary>
	/// Gets whether this selection state is currently selected.
	/// </summary>
	public bool IsSelected => Game.Gui.GetSelectionState(evenWhenTempDisabled: true) == this;

	/// <summary>
	/// Gets or sets whether this selection state should be cleared when the escape key is pressed.
	/// </summary>
	public virtual bool ClearOnEscape => true;

	/// <summary>
	/// Gets whether this election state should be cleared when the right mouse button is pressed.
	/// </summary>
	public virtual bool ClearOnRightClick => false;

	/// <summary>
	/// If true, clicking on the miniview shouldn't focus the main view on its tracked ship.
	/// </summary>
	public virtual bool DisableMiniviewClickToFocus => false;

	/// <summary>
	/// Gets whether camera panning using keys should be disabled.
	/// </summary>
	public virtual bool DisablePanUsingKeys => false;

	/// <summary>
	/// Gets whether camera panning using mouse should be disabled.
	/// </summary>
	public virtual bool DisablePanUsingMouse => false;

	/// <summary>
	/// Gets whether camera rotating using keys should be disabled.
	/// </summary>
	public virtual bool DisableRotateUsingKeys => false;

	/// <summary>
	/// Gets whether camera zoom should be disabled.
	/// </summary>
	public virtual bool DisableCameraZoom => false;

	/// <summary>
	/// Gets whether pieces of ships that split off should be allowed to be selected.
	/// </summary>
	public virtual bool DisableSplitShipSelection => false;

	/// <summary>
	/// Gets whether selection overlays for ships and parts should be disabled.
	/// </summary>
	public virtual bool DisableSelectionOverlays => false;

	/// <summary>
	/// Gets whether overlays for tentatively selected parts (i.e. those under the cursor or selection rect) should be hidden.
	/// </summary>
	public virtual bool DisableTentativePartSelectionOverlays => false;

	/// <summary>
	/// Gets whether this selection state permits normal player control.
	/// </summary>
	public virtual bool AllowPlayerControl => false;

	/// <summary>
	/// Gets whether this selection state permits normal ship commands.
	/// </summary>
	public virtual bool AllowShipCommands => false;

	/// <summary>
	/// Gets whether left-clicking the minimap should be disabled.
	/// </summary>
	public virtual bool DisableMinimapClicking => false;

	/// <summary>
	/// Gets whether the player should be able to use hotkeys to select ships.
	/// </summary>
	public virtual bool AllowShipSelectionHotkeys => false;

	/// <summary>
	/// Gets whether the player should be able to use hotkeys to select parts.
	/// </summary>
	public virtual bool AllowPartSelectionHotkeys => false;

	/// <summary>
	/// Gets whether this state being active will still allow the player to be able to interact with the miniview in the standard ways.
	/// </summary>
	public virtual bool AllowStandardMiniviewInteraction => false;

	/// <summary>
	/// Gets whether indicators should respond to user input.
	/// </summary>
	public virtual IndicatorInteractionsMode AllowIndicatorInteractions => IndicatorInteractionsMode.None;

	/// <summary>
	/// Gets whether the background grid should be hidden.
	/// </summary>
	public virtual bool HideBackgroundGrid => false;

	/// <summary>
	/// Gets whether this selection state has been temporarily disabled and should be treated as if it is not active.
	/// </summary>
	public virtual bool IsTempDisabled => false;

	/// <summary>
	/// Initializes a new BaseSelectionState.
	/// </summary>
	protected BaseSelectionState(GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		Game = game;
	}

	/// <summary>
	/// Will be called when this selection state is selected.
	/// </summary>
	public virtual void OnSelected()
	{
	}

	/// <summary>
	/// Will be called when this selection state is deselected.
	/// </summary>
	public virtual void OnDeselected()
	{
	}

	/// <summary>
	/// Will be called when this selection state should be reset.
	/// </summary>
	/// <returns>
	/// True if there was anything to reset.
	/// </returns>
	public virtual bool TryReset()
	{
		return false;
	}

	/// <summary>
	/// Draws the state immediately before the scene is drawn.
	/// </summary>
	public virtual void DrawUnderlay()
	{
	}

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	public virtual void DrawOverlay()
	{
	}

	/// <summary>
	/// Draws the state immediately after the gui is drawn.
	/// </summary>
	public virtual void DrawGuiOverlay()
	{
	}

	/// <summary>
	/// Draws the state immediately after the miniview scene is drawn.
	/// </summary>
	public virtual void DrawMiniviewOverlay()
	{
	}

	/// <summary>
	/// Draws the state immediately before the galaxy map is drawn (but on top of node connections).
	/// </summary>
	public virtual void DrawMapUnderlay(float scale)
	{
	}

	/// <summary>
	/// Draws the state immediately after the galaxy map is drawn.
	/// </summary>
	public virtual void DrawMapOverlay(float scale)
	{
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	void ISelectionState.Input()
	{
		if (Inputs.WorldMouseInputEnabled)
		{
			Input();
		}
		else
		{
			NoInput();
		}
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	public virtual void Input()
	{
	}

	/// <summary>
	/// Called in place of Input() while input is disabled.
	/// </summary>
	public virtual void NoInput()
	{
	}

	/// <summary>
	/// Handles user input for the miniview.
	/// </summary>
	public virtual void InputMiniview()
	{
	}

	/// <summary>
	/// Draws a rect over the specified area.
	/// </summary>
	public static void DrawRect(Rect rect, Color borderColor, Color fillColor)
	{
		App.Graphics.SetToMaterial(null);
		App.Graphics.Draw<Quad>(new Quad(rect, fillColor));
		App.Graphics.Draw<Seg>(new Seg(rect.LeftEdge, borderColor));
		App.Graphics.Draw<Seg>(new Seg(rect.TopEdge, borderColor));
		App.Graphics.Draw<Seg>(new Seg(rect.RightEdge, borderColor));
		App.Graphics.Draw<Seg>(new Seg(rect.BottomEdge, borderColor));
	}

	/// <summary>
	/// Draws a rect with an X over the specified area.
	/// </summary>
	public static void DrawXRect(Rect rect, Color borderColor, Color fillColor)
	{
		App.Graphics.SetToMaterial(null);
		App.Graphics.Draw<Quad>(new Quad(rect, fillColor));
		App.Graphics.Draw<Seg>(new Seg(rect.LeftEdge, borderColor));
		App.Graphics.Draw<Seg>(new Seg(rect.TopEdge, borderColor));
		App.Graphics.Draw<Seg>(new Seg(rect.RightEdge, borderColor));
		App.Graphics.Draw<Seg>(new Seg(rect.BottomEdge, borderColor));
		App.Graphics.Draw<Seg>(new Seg(new Segment(rect.TopLeftCorner, rect.BottomRightCorner), borderColor));
		App.Graphics.Draw<Seg>(new Seg(new Segment(rect.TopRightCorner, rect.BottomLeftCorner), borderColor));
	}

	/// <summary>
	/// Draws a small text label showing the specified text.
	/// </summary>
	public static void DrawText(Vector2 screenLoc, string text, HAlignment hAlignment = HAlignment.Left, VAlignment vAlignment = VAlignment.Top, bool background = true)
	{
		if (text.Length == 0)
		{
			return;
		}
		s_textRenderer.Text = text;
		s_textRenderer.Rect = new IntRect((IntVector2)screenLoc, in IntVector2.Zero);
		s_textRenderer.FontScale = GuiRoot.GlobalUIScale;
		s_textRenderer.HAlignment = hAlignment;
		s_textRenderer.VAlignment = vAlignment;
		if (background)
		{
			using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(App.Graphics)))
			{
				App.Graphics.SetToMaterial(null);
				Rect r = s_textRenderer.BoundingRect.Inflate(4f);
				App.Graphics.Draw<Quad>(new Quad(r, new Color(0f, 0f, 0f, 0.5f)));
			}
		}
		s_textRenderer.Draw();
	}

	/// <summary>
	/// Draws the specified text underneath the mouse cursor.
	/// </summary>
	public static void DrawTextUnderCursor(string text, bool background = true)
	{
		Vector2 screenLoc = (Vector2)App.Mouse.Location + new Vector2(5f, 40f) * GuiRoot.GlobalUIScale;
		DrawText(screenLoc, text, HAlignment.Left, VAlignment.Top, background);
	}

	/// <summary>
	/// Returns a part's upper-left location given the specified ship-relative point and part size.
	/// </summary>
	protected static IntVector2 GetPartLoc(Vector2 shipPoint, IntVector2 partSize)
	{
		Vector2 v = shipPoint;
		v.X += (float)(-partSize.X) / 2f + 0.5f;
		v.Y += (float)(-partSize.Y) / 2f + 0.5f;
		return Ship.GetCellFromShipLoc(v);
	}

	/// <summary>
	/// Returns the door location on the specified ship's blueprints that is close to the specified world point.
	/// </summary>
	protected static DoorLocation? GetBlueprintDoorLocation(Ship ship, Vector2 shipPoint)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		IntVector2 cell = GetPartLoc(shipPoint, IntVector2.One);
		DoorLocation door1 = new DoorLocation(cell, DoorOrientation.Horizontal);
		DoorLocation door2 = new DoorLocation(cell, DoorOrientation.Vertical);
		DoorLocation door3 = new DoorLocation(cell + new IntVector2(0, 1), DoorOrientation.Horizontal);
		DoorLocation door4 = new DoorLocation(cell + new IntVector2(1, 0), DoorOrientation.Vertical);
		return GetClosestValidBlueprintDoorLoc(ship, shipPoint, door1, door2, door3, door4);
	}

	/// <summary>
	/// Returns the closest of the specified blueprint door locations.
	/// </summary>
	private static DoorLocation? GetClosestValidBlueprintDoorLoc(Ship ship, Vector2 shipPoint, params DoorLocation[] doors)
	{
		DoorLocation? closest = null;
		float closestSqrDist = 0.09f;
		for (int i = 0; i < doors.Length; i++)
		{
			DoorLocation door = doors[i];
			BlueprintPart part1 = ship.BlueprintParts[door.Cell];
			BlueprintPart part2 = ship.BlueprintParts[door.OppositeCell];
			if ((part1 != null || part2 != null) && part1 != part2 && ((part1 != null && part1.Rules.IsWalled) || (part2 != null && part2.Rules.IsWalled) || (part1?.Rules.IsExternal ?? true) != (part2?.Rules.IsExternal ?? true)))
			{
				float sqrDist = shipPoint.DistanceSquaredTo(door.Center);
				if (sqrDist < closestSqrDist)
				{
					closest = door;
					closestSqrDist = sqrDist;
				}
			}
		}
		return closest;
	}

	/// <summary>
	/// Creates a floating text label displaying the specified cost at the specified position.
	/// </summary>
	protected void CreateFloatingCostText(ShipCost cost, Vector2 pos)
	{
		StringBuilder sb;
		using (TempStringBuilder.Alloc(out sb))
		{
			if (cost.Credits != 0)
			{
				sb.AppendLine(cost.Credits.ToXmlCostString());
			}
			foreach (var (resourceType, amount) in cost.Resources)
			{
				ResourceRules rr = resourceType.GetResourceRules();
				sb.AppendLine(rr.GetXmlResourceCostString(amount));
			}
			if (sb.Length > 0)
			{
				string text = sb.ToString().Trim();
				Game.Gui.CreateFloatingText(text, pos, Color.White, 1f, null, 1f, xmlFormatting: true);
			}
		}
	}

	/// <summary>
	/// Draws a small text label beneath the mouse cursor showing the specified cost.
	/// </summary>
	protected void DrawCostTextUnderCursor(ShipCost cost, Ship ship, bool showInsufficientCredits = true, bool showInsufficientResources = true, string? extraText = null)
	{
		string text = cost.GetXmlCostText(ship, showInsufficientCredits, showInsufficientResources);
		if (!string.IsNullOrEmpty(extraText))
		{
			text = ((text.Length <= 0) ? extraText : (text + "\n" + extraText));
		}
		DrawTextUnderCursor(text);
	}

	/// <summary>
	/// Outputs the total credits and resource costs for the specified collections of parts and doors.
	/// </summary>
	protected ShipCost GetCost(Ship ship, IEnumerable<PartInfo>? parts, IEnumerable<DoorInfo>? doors, bool returnFinalCost = true)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		ShipCost cost = ShipCost.Alloc();
		ConstructionMode conMode = Sim.Mode.GetConstructionMode(ship);
		switch (conMode)
		{
		case ConstructionMode.InstantCredits:
			if (parts != null)
			{
				foreach (PartInfo part in parts)
				{
					cost.Credits += part.Rules.Cost;
				}
			}
			if (doors == null)
			{
				break;
			}
			foreach (DoorInfo door in doors)
			{
				cost.Credits += door.Rules.Cost;
			}
			break;
		case ConstructionMode.InstantResources:
		case ConstructionMode.CrewResources:
			if (parts != null)
			{
				foreach (PartInfo part2 in parts)
				{
					(ID<ResourceRules>, int)[] resources = part2.Rules.Resources;
					for (int i = 0; i < resources.Length; i++)
					{
						var (resourceType, amount) = resources[i];
						cost.Resources.AddCount(resourceType, amount);
					}
				}
			}
			if (doors == null)
			{
				break;
			}
			foreach (DoorInfo door2 in doors)
			{
				(ID<ResourceRules>, int)[] resources2 = door2.Rules.Resources;
				for (int j = 0; j < resources2.Length; j++)
				{
					var (resourceType2, amount2) = resources2[j];
					cost.Resources.AddCount(resourceType2, amount2);
				}
			}
			break;
		default:
			throw new ArgumentOutOfRangeException();
		case ConstructionMode.InstantFree:
			break;
		}
		if (returnFinalCost)
		{
			ShipCost finalCost = GetFinalCost(ship, cost, conMode);
			cost.Dispose();
			cost = finalCost;
		}
		return cost;
	}

	/// <summary>
	/// Outputs the total credits and resource costs for the specified number of the specified type of part.
	/// </summary>
	protected ShipCost GetCost(Ship ship, PartRules part, int count, bool returnFinalCost = true)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		ShipCost cost = ShipCost.Alloc();
		ConstructionMode conMode = Sim.Mode.GetConstructionMode(ship);
		switch (conMode)
		{
		case ConstructionMode.InstantCredits:
			cost.Credits = part.Cost * count;
			break;
		case ConstructionMode.InstantResources:
		case ConstructionMode.CrewResources:
		{
			(ID<ResourceRules>, int)[] resources = part.Resources;
			for (int i = 0; i < resources.Length; i++)
			{
				var (resourceType, amount) = resources[i];
				cost.Resources.AddCount(resourceType, amount * count);
			}
			break;
		}
		default:
			throw new ArgumentOutOfRangeException();
		case ConstructionMode.InstantFree:
			break;
		}
		if (returnFinalCost)
		{
			ShipCost finalCost = GetFinalCost(ship, cost, conMode);
			cost.Dispose();
			cost = finalCost;
		}
		return cost;
	}

	/// <summary>
	/// Outputs the total credits and resource costs for the specified number of the specified type of door.
	/// </summary>
	protected ShipCost GetCost(Ship ship, DoorRules door, int count, bool returnFinalCost = true)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (door == null)
		{
			throw new ArgumentNullException("door");
		}
		ShipCost cost = ShipCost.Alloc();
		ConstructionMode conMode = Sim.Mode.GetConstructionMode(ship);
		switch (conMode)
		{
		case ConstructionMode.InstantCredits:
			cost.Credits = door.Cost * count;
			break;
		case ConstructionMode.InstantResources:
		case ConstructionMode.CrewResources:
		{
			(ID<ResourceRules>, int)[] resources = door.Resources;
			for (int i = 0; i < resources.Length; i++)
			{
				var (resourceType, amount) = resources[i];
				cost.Resources.AddCount(resourceType, amount * count);
			}
			break;
		}
		default:
			throw new ArgumentOutOfRangeException();
		case ConstructionMode.InstantFree:
			break;
		}
		if (returnFinalCost)
		{
			ShipCost finalCost = GetFinalCost(ship, cost, conMode);
			cost.Dispose();
			cost = finalCost;
		}
		return cost;
	}

	/// <summary>
	/// Returns the final ShipCost for the specified ShipCost.
	/// </summary>
	private ShipCost GetFinalCost(Ship ship, ShipCost cost, ConstructionMode conMode)
	{
		using TempDictionary<ID<ResourceRules>, int> availableResources = TempDictionary<ID<ResourceRules>, int>.Alloc();
		ship.Resources.GetUsableConstructionResources(availableResources, conMode == ConstructionMode.CrewResources, MPValueType.Displayed);
		using TempDictionary<ID<ResourceRules>, CostedQuantities> buyableResources = TempDictionary<ID<ResourceRules>, CostedQuantities>.Alloc();
		ship.Resources.GetBuyableConstructionResources(buyableResources, MPValueType.Displayed);
		using TempDictionary<ID<ResourceRules>, CostedQuantities> refundableResources = TempDictionary<ID<ResourceRules>, CostedQuantities>.Alloc();
		ship.Resources.GetRefundableConstructionResources(refundableResources, MPValueType.Displayed);
		ShipCost finalCost = ShipCost.GetItemFinalCost(Sim, cost, availableResources, buyableResources, refundableResources);
		foreach (CostedQuantities list in buyableResources.Values)
		{
			list.Dispose();
		}
		foreach (CostedQuantities list2 in refundableResources.Values)
		{
			list2.Dispose();
		}
		return finalCost;
	}

	/// <summary>
	/// Flashes the specified door, unless it is already flashing.
	/// </summary>
	protected async void FlashProhibitingDoor(CommonBaseDoor door)
	{
		if (s_flashingDoors.Add(door))
		{
			await BlueprintRenderer.FlashInvalidDoor(door, Game.Rules.GameGui.Build.ErrorFlashCount, Game.Rules.GameGui.Build.ErrorFlashInterval);
			s_flashingDoors.Remove(door);
		}
	}

	/// <summary>
	/// Plays the build error sound if it is not already playing.
	/// </summary>
	protected void PlayErrorSound()
	{
		Game.Gui.PlayErrorSound();
	}

	/// <summary>
	/// Attempts to get the text to display for the specified InvalidReason.
	/// </summary>
	protected static bool TryGetInvalidReasonText(InvalidReasons reasons, [MaybeNullWhen(false)] out string text)
	{
		if (reasons == InvalidReasons.None)
		{
			text = null;
			return false;
		}
		if (!_Get(InvalidReasons.ExistingPart, out text) && !_Get(InvalidReasons.MaxBordersExceeded, out text) && !_Get(InvalidReasons.ProhibitedZones, out text) && !_Get(InvalidReasons.NotContiguous, out text) && !_Get(InvalidReasons.CategorySlotsExceeded, out text) && !_Get(InvalidReasons.Blocked, out text))
		{
			return _Get(InvalidReasons.NotAllowed, out text);
		}
		return true;
		bool _Get(InvalidReasons reason, [MaybeNullWhen(false)] out string str)
		{
			if ((reasons & reason) != 0)
			{
				str = Strings.GetText("BuildBox/InvalidReasons/" + reason);
				return true;
			}
			str = null;
			return false;
		}
	}
}
