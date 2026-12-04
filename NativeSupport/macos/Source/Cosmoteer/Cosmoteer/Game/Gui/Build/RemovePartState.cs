using System.Collections.Generic;
using System.Linq;
using System.Text;
using Cosmoteer.Data;
using Cosmoteer.Game.Gui.Brushes;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Input;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Blueprints.Graphics;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui.Build;

/// <summary>
/// The state active when the erase part button is selected.
/// </summary>
internal class RemovePartState : BaseBuildState, TileBrush.IBrushable
{
	/// <summary>
	/// Identifies the current edit mode.
	/// </summary>
	private enum EditMode
	{
		None,
		RemovingParts,
		RemovingDoors,
		UnRemovingParts,
		UnRemovingDoors
	}

	private EditMode _editMode;

	private bool _isPressed;

	private IntVector2 _startLoc;

	private IntVector2? _appendStartLoc;

	private BlueprintPart? _lastHoverPart;

	private readonly List<(List<IntVector2>, CappedLine)> _crewPaths = new List<(List<IntVector2>, CappedLine)>();

	private readonly StringBuilder _extraCursorText = new StringBuilder();

	/// <summary>
	/// Gets whether this tool is compatible with custom brushes.
	/// </summary>
	public override bool IsBrushCompatible => true;

	/// <summary>
	/// Creates a new RemovePartState.
	/// </summary>
	public RemovePartState(GameRoot game, IBuildModeProvider buildModeProvider)
		: base(game, buildModeProvider)
	{
	}

	/// <summary>
	/// Will be called when this selection state is deselected.
	/// </summary>
	public override void OnDeselected()
	{
		_lastHoverPart = null;
	}

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	protected override void DrawOverlayImpl()
	{
		if (Game.Gui.Reacted)
		{
			return;
		}
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null)
		{
			_lastHoverPart = null;
			return;
		}
		using (App.Graphics.PushTransformMultiply(ship.WorldTransform))
		{
			EditMode editMode = _editMode;
			bool flag = ((editMode == EditMode.None || editMode == EditMode.RemovingDoors) ? true : false);
			BlueprintDoor existingBlueprintDoor = (flag ? ship.BlueprintDoors.GetDoorUnderWorldPoint(Sim.WorldMouseLoc) : null);
			if (existingBlueprintDoor != null)
			{
				using ShipUpdateInfo sui = ShipUpdateInfo.Alloc(ship);
				Rect r = Rect.CenteredOn(existingBlueprintDoor.Location.Center, existingBlueprintDoor.Rules.GetDoorSize(existingBlueprintDoor.Location.Orientation));
				Rules.RemovePartNineSlice.Draw(r, Direction.Zero, Color.White);
				DrawRemovePartXRect(r);
				sui.RemoveBlueprintDoor(existingBlueprintDoor, !IsEditingBlueprints);
				foreach (BlueprintDoor mirroredDoor in BaseBuildState.GetMirroredDoors(existingBlueprintDoor))
				{
					r = Rect.CenteredOn(mirroredDoor.Location.Center, mirroredDoor.Rules.GetDoorSize(mirroredDoor.Location.Orientation));
					Rules.RemovePartNineSlice.Draw(r, Direction.Zero, Color.White);
					DrawRemovePartXRect(r);
					sui.RemoveBlueprintDoor(mirroredDoor, !IsEditingBlueprints);
				}
				DrawCostTextUnderCursor(sui);
				_lastHoverPart = null;
				return;
			}
			bool flag2 = !IsEditingBlueprints;
			bool flag3 = flag2;
			if (flag3)
			{
				editMode = _editMode;
				flag = ((editMode == EditMode.None || editMode == EditMode.UnRemovingDoors) ? true : false);
				flag3 = flag;
			}
			Door existingDoor = (flag3 ? ship.Doors.GetDoorUnderWorldPoint(Sim.WorldMouseLoc) : null);
			if (existingDoor != null && existingDoor.MatchingBlueprintDoor == null && ship.BlueprintDoors.CanAddDoorAt(existingDoor.Location))
			{
				using (ShipUpdateInfo sui2 = ShipUpdateInfo.Alloc(ship))
				{
					Rect r2 = Rect.CenteredOn(existingDoor.Location.Center, existingDoor.Rules.GetDoorSize(existingDoor.Location.Orientation));
					Rules.UnRemovePartNineSlice.Draw(r2, Direction.Zero, Color.White);
					sui2.TryAddBlueprintDoor(existingDoor.Rules, existingDoor.Location, !IsEditingBlueprints, allowOverwrite: false, force: true);
					foreach (Door mirroredDoor2 in BaseBuildState.GetMirroredDoors(existingDoor))
					{
						if (mirroredDoor2.MatchingBlueprintDoor == null && ship.BlueprintDoors.CanAddDoorAt(mirroredDoor2.Location))
						{
							r2 = Rect.CenteredOn(mirroredDoor2.Location.Center, mirroredDoor2.Rules.GetDoorSize(mirroredDoor2.Location.Orientation));
							Rules.RemovePartNineSlice.Draw(r2, Direction.Zero, Color.White);
							sui2.TryAddBlueprintDoor(mirroredDoor2.Rules, mirroredDoor2.Location, !IsEditingBlueprints, allowOverwrite: false, force: true);
						}
					}
					using ShipCost cost = GetCost(sui2);
					DrawCostTextUnderCursor(cost, ship);
					_lastHoverPart = null;
					return;
				}
			}
			bool flag4 = !IsEditingBlueprints;
			bool flag5 = flag4;
			if (flag5)
			{
				editMode = _editMode;
				flag = ((editMode == EditMode.None || editMode == EditMode.UnRemovingParts) ? true : false);
				flag5 = flag;
			}
			Vector2 worldCenter;
			InvalidReasons reasons;
			if (flag5)
			{
				using TempHashSet<Part> partsToUnRemove = TempHashSet<Part>.Alloc();
				using TempHashSet<Door> doorsToUnRemove = TempHashSet<Door>.Alloc();
				GetPartsToUnRemove(ship, partsToUnRemove, doorsToUnRemove, out worldCenter);
				using TempList<PartInfo> partsToAdd = TempList<PartInfo>.Alloc(partsToUnRemove.Select((Part p) => new PartInfo(p)));
				using TempList<DoorInfo> doorsToAdd = TempList<DoorInfo>.Alloc(doorsToUnRemove.Select((Door d) => new DoorInfo(d)));
				if (partsToAdd.Count <= 0)
				{
					goto end_IL_046f;
				}
				using (ShipUpdateInfo sui3 = ShipUpdateInfo.Alloc(ship))
				{
					sui3.TryAddBlueprintParts(partsToAdd, !IsEditingBlueprints, allowOverwrite: false, addDoors: false, hireCrew: false, out reasons, doorsToAdd, force: true);
					foreach (Part part in partsToUnRemove)
					{
						Rules.UnRemovePartNineSlice.Draw(part.Rect, Direction.Zero, Color.White);
					}
					using ShipCost cost2 = GetCost(sui3);
					DrawCostTextUnderCursor(cost2, ship);
				}
				goto end_IL_0041;
				end_IL_046f:;
			}
			editMode = _editMode;
			if ((uint)editMode <= 1u)
			{
				using TempHashSet<BlueprintPart> partsToRemove = TempHashSet<BlueprintPart>.Alloc();
				StringBuilder sb;
				using (TempStringBuilder.Alloc(out sb))
				{
					GetPartsToRemove(ship, partsToRemove, out worldCenter, out var singleOrMirrored, sb);
					if (partsToRemove.Count > 0)
					{
						using ShipUpdateInfo sui4 = ShipUpdateInfo.Alloc(ship);
						foreach (BlueprintPart part2 in partsToRemove)
						{
							if (singleOrMirrored)
							{
								DrawBuffInfoForPart(part2);
								NetworkBlueprintValueOverlayHandler.DrawForPart(part2);
							}
							Rules.RemovePartNineSlice.Draw(part2.Rect, Direction.Zero, Color.White);
							DrawRemovePartXRect(part2.Rect);
							sui4.TryRemoveBlueprintPart(part2, !IsEditingBlueprints, out reasons, force: true);
						}
						DrawCrewPaths(_crewPaths);
						DrawCostTextUnderCursor(sui4, sb.ToString());
					}
					else if (sb.Length > 0)
					{
						BaseSelectionState.DrawTextUnderCursor(sb.ToString());
					}
				}
			}
			end_IL_0041:;
		}
		Part physicalPartUnderCursor = ship.Parts.GetPartUnderWorldPoint(Sim.WorldMouseLoc);
		if (physicalPartUnderCursor != null && physicalPartUnderCursor.Damage > 0)
		{
			Sim.Overlays.DrawStatusBarsFor(physicalPartUnderCursor, drawControlGroups: false, drawProgressBars: false);
		}
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	protected override void InputImpl()
	{
		Game.Cursor = Rules.RemovePartCursor;
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null)
		{
			return;
		}
		Vector2 shipMouseLoc = ship.TransformPointFromWorld(Sim.WorldMouseLoc);
		IntVector2 partLoc = BaseSelectionState.GetPartLoc(shipMouseLoc, IntVector2.One);
		EditMode editMode = _editMode;
		if ((editMode == EditMode.None || editMode == EditMode.RemovingDoors) ? true : false)
		{
			BlueprintDoor doorUnderCursor = ship.BlueprintDoors.GetDoorUnderWorldPoint(Sim.WorldMouseLoc);
			if (doorUnderCursor != null)
			{
				if (Settings.PartToolTips)
				{
					Game.Gui.SetGameObjectForToolTip(doorUnderCursor);
				}
				if ((bool)Inputs.Game.UseTool)
				{
					using ShipUpdateInfo sui = ShipUpdateInfo.Alloc(ship);
					sui.RemoveBlueprintDoor(doorUnderCursor, !IsEditingBlueprints);
					foreach (BlueprintDoor mirroredDoor in BaseBuildState.GetMirroredDoors(doorUnderCursor))
					{
						sui.RemoveBlueprintDoor(mirroredDoor, !IsEditingBlueprints);
					}
					TryApplyUpdate(sui, doorUnderCursor.WorldCenter);
					_editMode = EditMode.RemovingDoors;
				}
			}
		}
		bool flag = !IsEditingBlueprints;
		bool flag2 = flag;
		bool flag3;
		if (flag2)
		{
			editMode = _editMode;
			flag3 = ((editMode == EditMode.None || editMode == EditMode.UnRemovingDoors) ? true : false);
			flag2 = flag3;
		}
		if (flag2)
		{
			Door doorUnderCursor2 = ship.Doors.GetDoorUnderWorldPoint(Sim.WorldMouseLoc);
			if (doorUnderCursor2 != null && doorUnderCursor2.MatchingBlueprintDoor == null && ship.BlueprintDoors.CanAddDoorAt(doorUnderCursor2.Location))
			{
				if (Settings.PartToolTips)
				{
					Game.Gui.SetGameObjectForToolTip(doorUnderCursor2);
				}
				if ((bool)Inputs.Game.UseTool)
				{
					using ShipUpdateInfo sui2 = ShipUpdateInfo.Alloc(ship);
					sui2.TryAddBlueprintDoor(doorUnderCursor2.Rules, doorUnderCursor2.Location, !IsEditingBlueprints, allowOverwrite: false);
					foreach (Door mirroredDoor2 in BaseBuildState.GetMirroredDoors(doorUnderCursor2))
					{
						if (mirroredDoor2.MatchingBlueprintDoor == null && ship.BlueprintDoors.CanAddDoorAt(mirroredDoor2.Location))
						{
							sui2.TryAddBlueprintDoor(mirroredDoor2.Rules, mirroredDoor2.Location, !IsEditingBlueprints, allowOverwrite: false);
						}
					}
					TryApplyUpdate(sui2, doorUnderCursor2.WorldCenter);
					_editMode = EditMode.UnRemovingDoors;
				}
			}
		}
		bool flag4 = !IsEditingBlueprints;
		bool flag5 = flag4;
		if (flag5)
		{
			editMode = _editMode;
			flag3 = ((editMode == EditMode.None || editMode == EditMode.UnRemovingParts) ? true : false);
			flag5 = flag3;
		}
		if (flag5)
		{
			if (Settings.PartToolTips)
			{
				Part partUnderCursor = ship.Parts[partLoc];
				if (partUnderCursor != null)
				{
					Game.Gui.SetGameObjectForToolTip(partUnderCursor);
				}
			}
			if ((bool)Inputs.Game.UseTool)
			{
				using TempHashSet<Part> partsToUnRemove = TempHashSet<Part>.Alloc();
				using TempHashSet<Door> doorsToUnRemove = TempHashSet<Door>.Alloc();
				GetPartsToUnRemove(ship, partsToUnRemove, doorsToUnRemove, out var worldCenter);
				using TempList<PartInfo> partsToAdd = TempList<PartInfo>.Alloc(partsToUnRemove.Select((Part p) => new PartInfo(p)));
				using TempList<DoorInfo> doorsToAdd = TempList<DoorInfo>.Alloc(doorsToUnRemove.Select((Door d) => new DoorInfo(d)));
				if (partsToAdd.Count > 0)
				{
					using ShipUpdateInfo sui3 = ShipUpdateInfo.Alloc(ship);
					if (sui3.TryAddBlueprintParts(partsToAdd, !IsEditingBlueprints, allowOverwrite: false, addDoors: false, hireCrew: false, out var reasons, doorsToAdd))
					{
						TryApplyUpdate(sui3, worldCenter);
					}
					else
					{
						PlayErrorSound();
						if (Inputs.Game.UseTool.WasPressed && BaseSelectionState.TryGetInvalidReasonText(reasons, out string text))
						{
							Game.Gui.CreateFloatingText(text, Sim.WorldMouseLoc, Color.White, 1f, null, 1f, xmlFormatting: true);
						}
					}
					_editMode = EditMode.UnRemovingParts;
				}
			}
		}
		editMode = _editMode;
		flag3 = (uint)editMode <= 1u;
		if (flag3)
		{
			if (Settings.PartToolTips)
			{
				BlueprintPart partUnderCursor2 = ship.BlueprintParts[partLoc];
				if (partUnderCursor2 != null)
				{
					Game.Gui.SetGameObjectForToolTip(partUnderCursor2);
				}
			}
			bool execOnRelease = _buildModeProvider.Brush.UseDragMode;
			if (Inputs.Game.UseTool.WasPressed || (_isPressed && ((bool)Inputs.Game.UseTool || (execOnRelease && Inputs.Game.UseTool.WasReleased))))
			{
				using TempHashSet<BlueprintPart> partsToRemove = TempHashSet<BlueprintPart>.Alloc();
				GetPartsToRemove(ship, partsToRemove, out var worldCenter2, out flag3, null);
				using TempList<BlueprintPart> toRemove = TempList<BlueprintPart>.Alloc(partsToRemove);
				if (toRemove.Count > 0 && (!execOnRelease || Inputs.Game.UseTool.WasReleased))
				{
					using ShipUpdateInfo sui4 = ShipUpdateInfo.Alloc(ship);
					if (sui4.TryRemoveBlueprintParts(toRemove, !IsEditingBlueprints, out var reasons2))
					{
						TryApplyUpdate(sui4, worldCenter2);
					}
					else
					{
						sui4.Clear();
						sui4.TryRemoveBlueprintParts(toRemove, mirrorPhysical: false, out reasons2, force: true);
						sui4.TestValidity(!IsEditingBlueprints, out reasons2, (BlueprintPart bp) =>
						{
							Game.Gui.FlashProhibitingPart(bp, flashProhibitedZone: false, IsEditingBlueprints);
						});
						PlayErrorSound();
					}
				}
				_editMode = EditMode.RemovingParts;
				_isPressed = Inputs.Game.UseTool;
			}
			else
			{
				_isPressed = false;
			}
		}
		if (!Inputs.Game.UseTool)
		{
			_editMode = EditMode.None;
		}
	}

	/// <summary>
	/// Fills the specified collection with the parts that should be removed.
	/// </summary>
	private void GetPartsToRemove(Ship ship, HashSet<BlueprintPart> parts, out Vector2 worldCenter, out bool singleOrMirrored, StringBuilder? cursorText)
	{
		TileBrush brush = _buildModeProvider.Brush;
		IntVector2 partLoc = BaseSelectionState.GetPartLoc(ship.TransformPointFromWorld(Sim.WorldMouseLoc) + brush.CursorOffset, IntVector2.One);
		IntRect bounds = IntRect.Zero;
		BlueprintPart existingPart = ship.BlueprintParts[partLoc];
		if (existingPart != null)
		{
			if (existingPart != _lastHoverPart)
			{
				_crewPaths.Clear();
				_extraCursorText.Clear();
				GetCrewPathInfo(ship, existingPart, _crewPaths, _extraCursorText, (PartInfo part2, ID<PartToggleGuiRules> id) => GetToggleMode(ship, part2, id));
			}
			_lastHoverPart = existingPart;
		}
		else
		{
			_crewPaths.Clear();
			_extraCursorText.Clear();
			_lastHoverPart = null;
		}
		if (Inputs.Game.UseTool.WasPressed || (!Inputs.Game.UseTool && !Inputs.Game.UseTool.WasReleased))
		{
			_startLoc = partLoc;
		}
		IntVector2 startPartLoc = ((!_appendStartLoc.HasValue || !Inputs.Design.AppendShapeMode) ? _startLoc : _appendStartLoc.Value);
		if (Inputs.Game.UseTool.WasReleased)
		{
			_appendStartLoc = partLoc;
		}
		using TempList<IntVector2> tiles = TempList<IntVector2>.Alloc();
		brush.GetTiles(startPartLoc, partLoc, tiles, ship, this, cursorText);
		int unmirroredCount = 0;
		foreach (IntVector2 tile in tiles)
		{
			BlueprintPart part = ship.BlueprintParts[tile];
			if (part == null)
			{
				continue;
			}
			if (parts.Add(part))
			{
				unmirroredCount++;
			}
			foreach (BlueprintPart mirroredPart in BaseBuildState.GetMirroredParts(part))
			{
				parts.Add(mirroredPart);
			}
			bounds = ((!(bounds == IntRect.Zero)) ? IntRect.BoundRects(in bounds, part.Rect) : part.Rect);
		}
		singleOrMirrored = unmirroredCount == 1;
		worldCenter = ship.TransformPointToWorld(((Rect)bounds).Center);
		if (cursorText != null && _extraCursorText.Length > 0)
		{
			cursorText.Append(_extraCursorText);
		}
	}

	/// <summary>
	/// Fills the specified collection with the parts whose removal should be canceled.
	/// </summary>
	private void GetPartsToUnRemove(Ship ship, HashSet<Part> parts, HashSet<Door> doors, out Vector2 worldCenter)
	{
		Part partUnderCursor = ship.Parts.GetPartUnderWorldPoint(Sim.WorldMouseLoc);
		IntRect bounds = IntRect.Zero;
		if (partUnderCursor != null && partUnderCursor.MatchingBlueprintPart == null && !ship.BlueprintParts.HasPartAt(partUnderCursor.Rect))
		{
			parts.Add(partUnderCursor);
			foreach (Part mirroredPart in BaseBuildState.GetMirroredParts(partUnderCursor))
			{
				if (mirroredPart.MatchingBlueprintPart == null && !ship.BlueprintParts.HasPartAt(mirroredPart.Rect))
				{
					parts.Add(mirroredPart);
				}
			}
			bounds = ((!(bounds == IntRect.Zero)) ? IntRect.BoundRects(in bounds, partUnderCursor.Rect) : partUnderCursor.Rect);
		}
		if (parts.Count > 0)
		{
			using (ship.BlueprintParts.StartTempValidityCheckUpdate())
			{
				foreach (Part part in parts)
				{
					ship.BlueprintParts.CreateBlueprintPart(part.Rules, part.Location, part.Rotation, part.FlipX);
				}
				foreach (Part part2 in parts)
				{
					foreach (Door door in part2.GetDoors())
					{
						if (door.MatchingBlueprintDoor == null && ship.BlueprintDoors.CanAddDoorAt(door.Location))
						{
							doors.Add(door);
						}
					}
				}
				foreach (Part part3 in parts)
				{
					ship.BlueprintParts.RemoveBlueprintPart(part3.MatchingBlueprintPart, removeDoors: false);
				}
			}
		}
		worldCenter = ship.TransformPointToWorld(((Rect)bounds).Center);
	}

	/// <summary>
	/// Returns whether the specified tile is prohibited.
	/// </summary>
	/// <param name="inBounds">True if the tile is within the ship bounds, otherwise false.</param>
	bool TileBrush.IBrushable.IsProhibitedTile(Ship ship, IntVector2 tile, out bool inBounds)
	{
		inBounds = ship.Rules.MaxBorders.Contains(in tile);
		if (!inBounds)
		{
			return !ship.BlueprintParts.HasPartAt(tile);
		}
		return false;
	}

	/// <summary>
	/// Returns an object that can be used to represent the "type" of the specified tile.
	/// </summary>
	object? TileBrush.IBrushable.GetTileType(Ship ship, IntVector2 tile)
	{
		return ship.BlueprintParts[tile]?.Rules;
	}
}
