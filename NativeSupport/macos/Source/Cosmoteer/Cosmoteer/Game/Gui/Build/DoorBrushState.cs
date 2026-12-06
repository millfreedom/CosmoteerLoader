using System;
using System.Collections.Generic;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Input;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Repairs;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Pooling;
using Halfling.Timing;

namespace Cosmoteer.Game.Gui.Build;

/// <summary>
/// The state active when the add door tool is selected.
/// </summary>
internal class DoorBrushState : BaseBuildState
{
	private readonly DoorRules _door;

	private readonly HashSet<DoorLocation> _addedDoors = new HashSet<DoorLocation>();

	private Time _timeSelected;

	private readonly Vector2 _mouseLocOffset;

	private DoorLocation? _grabbedDoorLoc;

	protected bool _isPressed;

	/// <summary>
	/// Creates a new DoorBrushState.
	/// </summary>
	public DoorBrushState(GameRoot game, IBuildModeProvider buildModeProvider, DoorRules door, Vector2 mouseLocOffset = default(Vector2), DoorLocation? grabbedDoorLoc = null)
		: base(game, buildModeProvider)
	{
		if (door == null)
		{
			throw new ArgumentNullException("door");
		}
		_door = door;
		_mouseLocOffset = mouseLocOffset;
		_grabbedDoorLoc = grabbedDoorLoc;
	}

	/// <summary>
	/// Will be called when this selection state is selected.
	/// </summary>
	public override void OnSelected()
	{
		_timeSelected = App.Clock.Time;
		Settings.ShowInteriors = true;
	}

	/// <summary>
	/// Will be called when this selection state is deselected.
	/// </summary>
	public override void OnDeselected()
	{
		_isPressed = false;
	}

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	protected override void DrawOverlayImpl()
	{
		if (!Settings.ShowInteriors)
		{
			Game.Gui.StateSelectionManager.ClearSelected();
			return;
		}
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null || ship.Rules != _door.ShipRules)
		{
			return;
		}
		DrawValidDoorLocations(ship);
		if (Game.Gui.Reacted)
		{
			return;
		}
		Vector2 shipMouseLoc = ship.TransformPointFromWorld(Sim.WorldMouseLoc);
		using (App.Graphics.PushTransformMultiply(ship.WorldTransform))
		{
			DoorLocation? doorLoc = BaseSelectionState.GetBlueprintDoorLocation(ship, shipMouseLoc + _mouseLocOffset);
			if (doorLoc.HasValue)
			{
				using (ShipUpdateInfo sui = ShipUpdateInfo.Alloc(ship))
				{
					using TempList<DoorInfo> toAdd = TempList<DoorInfo>.Alloc();
					GetDoorsToAdd(ship, doorLoc.Value, toAdd);
					using TempList<DoorInfo> rebuilt = TempList<DoorInfo>.Alloc();
					if (!IsEditingBlueprints)
					{
						for (int i = toAdd.Count - 1; i >= 0; i--)
						{
							DoorInfo di = toAdd[i];
							DestroyedDoor dd = ship.DestroyedDoors.GetExactDoor(di.Rules, di.Location);
							if (dd != null)
							{
								sui.TryRebuildDoor(dd, out var _);
								toAdd.RemoveAt(i);
								rebuilt.Add(di);
							}
						}
					}
					bool valid = sui.TryAddBlueprintDoors(toAdd, !IsEditingBlueprints, Settings.BuildAllowOverwrite);
					if (valid)
					{
						foreach (DoorInfo di2 in sui.BlueprintDoorsToRemove)
						{
							Rect r = Rect.CenteredOn(di2.Location.Center, di2.Rules.GetDoorSize(di2.Location.Orientation));
							DrawRemovePartXRect(r);
						}
					}
					foreach (DoorInfo di3 in toAdd)
					{
						_door.DrawBlueprint(di3.Location.Center, 0f, di3.Location.Orientation, Color.White, valid);
					}
					foreach (DoorInfo di4 in rebuilt)
					{
						_door.DrawBlueprint(di4.Location.Center, 0f, di4.Location.Orientation, Color.White, valid);
					}
					using ShipCost cost = (valid ? GetCost(sui) : GetCost(ship, null, toAdd));
					DrawCostTextUnderCursor(cost, ship);
					return;
				}
			}
			using TempDictionary<Vector2, DoorOrientation> doorsToDraw = TempDictionary<Vector2, DoorOrientation>.Alloc();
			doorsToDraw.Add(shipMouseLoc, DoorOrientation.Vertical);
			Vector2 key;
			DoorOrientation value;
			if (ship.Metadata.BuildMirrorEnabled)
			{
				if ((ship.Metadata.BuildMirrorAxis & MirrorAxis.Vertical) != 0)
				{
					using TempList<KeyValuePair<Vector2, DoorOrientation>> toMirror = TempList<KeyValuePair<Vector2, DoorOrientation>>.Alloc(doorsToDraw);
					foreach (KeyValuePair<Vector2, DoorOrientation> item in toMirror)
					{
						item.Deconstruct(out key, out value);
						Vector2 loc = key;
						DoorOrientation orientation = value;
						Vector2 mirroredLoc = Ship.MirrorPointX(loc, ship.Metadata.GetBuildCenterlineX());
						doorsToDraw[mirroredLoc] = orientation;
					}
				}
				if ((ship.Metadata.BuildMirrorAxis & MirrorAxis.Horizontal) != 0)
				{
					using TempList<KeyValuePair<Vector2, DoorOrientation>> toMirror2 = TempList<KeyValuePair<Vector2, DoorOrientation>>.Alloc(doorsToDraw);
					foreach (KeyValuePair<Vector2, DoorOrientation> item2 in toMirror2)
					{
						item2.Deconstruct(out key, out value);
						Vector2 loc2 = key;
						DoorOrientation orientation2 = value;
						Vector2 mirroredLoc2 = Ship.MirrorPointY(loc2, ship.Metadata.GetBuildCenterlineY());
						doorsToDraw[mirroredLoc2] = orientation2;
					}
				}
				if ((ship.Metadata.BuildMirrorAxis & MirrorAxis.DiagonalNESW) != 0)
				{
					using TempList<KeyValuePair<Vector2, DoorOrientation>> toMirror3 = TempList<KeyValuePair<Vector2, DoorOrientation>>.Alloc(doorsToDraw);
					foreach (KeyValuePair<Vector2, DoorOrientation> item3 in toMirror3)
					{
						item3.Deconstruct(out key, out value);
						Vector2 loc3 = key;
						DoorOrientation orientation3 = value;
						Vector2 mirroredLoc3 = Ship.MirrorPointNESW(loc3, ship.Metadata.GetBuildCenterlineNESW());
						doorsToDraw[mirroredLoc3] = orientation3.Opposite();
					}
				}
				if ((ship.Metadata.BuildMirrorAxis & MirrorAxis.DiagonalNWSE) != 0)
				{
					using TempList<KeyValuePair<Vector2, DoorOrientation>> toMirror4 = TempList<KeyValuePair<Vector2, DoorOrientation>>.Alloc(doorsToDraw);
					foreach (KeyValuePair<Vector2, DoorOrientation> item4 in toMirror4)
					{
						item4.Deconstruct(out key, out value);
						Vector2 loc4 = key;
						DoorOrientation orientation4 = value;
						Vector2 mirroredLoc4 = Ship.MirrorPointNWSE(loc4, ship.Metadata.GetBuildCenterlineNWSE());
						doorsToDraw[mirroredLoc4] = orientation4.Opposite();
					}
				}
			}
			foreach (KeyValuePair<Vector2, DoorOrientation> item5 in doorsToDraw)
			{
				item5.Deconstruct(out key, out value);
				Vector2 loc5 = key;
				DoorOrientation orientation5 = value;
				_door.DrawBlueprint(loc5, Sim.Camera.WorldRotation, orientation5, Color.White, valid: false);
			}
			using ShipCost cost2 = GetCost(ship, _door, doorsToDraw.Count);
			DrawCostTextUnderCursor(cost2, ship);
		}
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	protected override void InputImpl()
	{
		if (!Inputs.Game.UseTool)
		{
			_addedDoors.Clear();
		}
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null || ship.Rules != _door.ShipRules)
		{
			return;
		}
		bool execOnRelease = ExecuteOnRelease(ship);
		if (Inputs.Game.UseTool.WasPressed || (_isPressed && ((bool)Inputs.Game.UseTool || (execOnRelease && Inputs.Game.UseTool.WasReleased))))
		{
			if (!execOnRelease || Inputs.Game.UseTool.WasReleased)
			{
				using ShipUpdateInfo sui = ShipUpdateInfo.Alloc(ship);
				DoorLocation? doorLoc = BaseSelectionState.GetBlueprintDoorLocation(ship, ship.TransformPointFromWorld(Sim.WorldMouseLoc) + _mouseLocOffset);
				if (doorLoc.HasValue && !_addedDoors.Contains(doorLoc.Value))
				{
					using TempList<DoorInfo> toAdd = TempList<DoorInfo>.Alloc();
					GetDoorsToAdd(ship, doorLoc.Value, toAdd);
					if (!IsEditingBlueprints)
					{
						for (int i = toAdd.Count - 1; i >= 0; i--)
						{
							DoorInfo di = toAdd[i];
							DestroyedDoor dd = ship.DestroyedDoors.GetExactDoor(di.Rules, di.Location);
							if (dd != null)
							{
								sui.TryRebuildDoor(dd, out var _, force: true);
								toAdd.RemoveAt(i);
								_addedDoors.Add(di.Location);
							}
						}
					}
					if (sui.TryAddBlueprintDoors(toAdd, !IsEditingBlueprints, Settings.BuildAllowOverwrite))
					{
						if (TryApplyUpdate(sui, ship.TransformPointToWorld(doorLoc.Value.Center)))
						{
							foreach (DoorInfo di2 in toAdd)
							{
								_addedDoors.Add(di2.Location);
							}
						}
					}
					else if (_addedDoors.Count == 0)
					{
						PlayErrorSound();
					}
				}
			}
			_isPressed = Inputs.Game.UseTool;
		}
		else
		{
			_isPressed = false;
		}
	}

	/// <summary>
	/// Fills the specified list with the doors that should be added to the ship.
	/// </summary>
	private void GetDoorsToAdd(Ship ship, DoorLocation doorLoc, List<DoorInfo> doors)
	{
		TempDictionary<BlueprintPart, int> partDoorCounts;
		if ((bool)Inputs.Design.FillAllDoors && ship.BlueprintDoors.CanAddDoorAt(doorLoc, allowOverwrite: false, checkMaxDoors: false, !IsEditingBlueprints))
		{
			partDoorCounts = TempDictionary<BlueprintPart, int>.Alloc();
			try
			{
				using TempList<DoorLocation> doorLocs = TempList<DoorLocation>.Alloc(ship.BlueprintDoors.GetAllValidDoorLocations(checkMaxDoors: true, !IsEditingBlueprints));
				doorLocs.Remove(doorLoc);
				doorLocs.Insert(0, doorLoc);
				foreach (DoorLocation dl in doorLocs)
				{
					BlueprintPart part1 = ship.BlueprintParts[dl.Cell];
					BlueprintPart part2 = ship.BlueprintParts[dl.OppositeCell];
					if (dl == doorLoc || (_CheckDoorCount(part1) && _CheckDoorCount(part2)))
					{
						_AddDoorCount(part1);
						_AddDoorCount(part2);
						doors.Add(new DoorInfo(_door, dl));
					}
				}
				return;
			}
			finally
			{
				if (partDoorCounts != null)
				{
					((IDisposable)partDoorCounts).Dispose();
				}
			}
		}
		doors.Add(new DoorInfo(_door, doorLoc));
		foreach (DoorLocation mirrored in GetMirroredDoorLocations(ship, doorLoc))
		{
			doors.Add(new DoorInfo(_door, mirrored));
		}
		void _AddDoorCount(BlueprintPart? blueprintPart)
		{
			if (blueprintPart != null)
			{
				if (!partDoorCounts.TryGetValue(blueprintPart, out var count))
				{
					count = ship.BlueprintDoors.CountBordering(blueprintPart);
				}
				partDoorCounts[blueprintPart] = count + 1;
			}
		}
		bool _CheckDoorCount(BlueprintPart? blueprintPart)
		{
			if (blueprintPart == null)
			{
				return true;
			}
			if (!partDoorCounts.TryGetValue(blueprintPart, out var count))
			{
				count = ship.BlueprintDoors.CountBordering(blueprintPart);
			}
			return count < blueprintPart.Rules.MaxDoors;
		}
	}

	/// <summary>
	/// Returns the mirrors of the specified door location depending on the current mirror settings.
	/// </summary>
	private static IEnumerable<DoorLocation> GetMirroredDoorLocations(Ship ship, DoorLocation loc)
	{
		if (!ship.Metadata.BuildMirrorEnabled)
		{
			yield break;
		}
		using TempHashSet<DoorLocation> mirroredDoors = TempHashSet<DoorLocation>.Alloc();
		mirroredDoors.Add(loc);
		if ((ship.Metadata.BuildMirrorAxis & MirrorAxis.Vertical) != 0)
		{
			using TempList<DoorLocation> toMirror = TempList<DoorLocation>.Alloc(mirroredDoors);
			foreach (DoorLocation item in toMirror)
			{
				DoorLocation locX = item.FlipX(ship.Metadata.GetBuildCenterlineX());
				if (mirroredDoors.Add(locX))
				{
					yield return locX;
				}
			}
		}
		if ((ship.Metadata.BuildMirrorAxis & MirrorAxis.Horizontal) != 0)
		{
			using TempList<DoorLocation> toMirror = TempList<DoorLocation>.Alloc(mirroredDoors);
			foreach (DoorLocation item2 in toMirror)
			{
				DoorLocation locY = item2.FlipY(ship.Metadata.GetBuildCenterlineY());
				if (mirroredDoors.Add(locY))
				{
					yield return locY;
				}
			}
		}
		if ((ship.Metadata.BuildMirrorAxis & MirrorAxis.DiagonalNESW) != 0)
		{
			using TempList<DoorLocation> toMirror = TempList<DoorLocation>.Alloc(mirroredDoors);
			foreach (DoorLocation item3 in toMirror)
			{
				DoorLocation locNESW = item3.FlipNESW(ship.Metadata.GetBuildCenterlineNESW());
				if (mirroredDoors.Add(locNESW))
				{
					yield return locNESW;
				}
			}
		}
		if ((ship.Metadata.BuildMirrorAxis & MirrorAxis.DiagonalNWSE) == 0)
		{
			yield break;
		}
		using TempList<DoorLocation> nwseItems = TempList<DoorLocation>.Alloc(mirroredDoors);
		foreach (DoorLocation item4 in nwseItems)
		{
			DoorLocation locNWSE = item4.FlipNWSE(ship.Metadata.GetBuildCenterlineNWSE());
			if (mirroredDoors.Add(locNWSE))
			{
				yield return locNWSE;
			}
		}
	}

	/// <summary>
	/// Draws all valid door locations for the specified ship.
	/// </summary>
	private void DrawValidDoorLocations(Ship ship)
	{
		if (ship.Rules.DefaultDoor == null)
		{
			return;
		}
		using (App.Graphics.PushTransformMultiply(ship.WorldTransform))
		{
			foreach (DoorLocation dl in ship.BlueprintDoors.GetAllValidDoorLocations(checkMaxDoors: false, !IsEditingBlueprints))
			{
				Color c = Color.Lerp(in Rules.LegalDoorLocationColor1, in Rules.LegalDoorLocationColor2, Mathx.Wave(App.Clock.Time - _timeSelected, Rules.LegalDoorLocationInterval));
				ship.Rules.DefaultDoor.DrawBlueprint(dl.Center, 0f, dl.Orientation, c, valid: true);
			}
		}
	}

	/// <summary>
	/// Returns whether the doors should be added on mouse release instead of mouse press.
	/// </summary>
	protected bool ExecuteOnRelease(Ship ship)
	{
		if (_grabbedDoorLoc.HasValue)
		{
			if (BaseSelectionState.GetBlueprintDoorLocation(ship, ship.TransformPointFromWorld(Sim.WorldMouseLoc) + _mouseLocOffset) != _grabbedDoorLoc.Value)
			{
				_grabbedDoorLoc = new DoorLocation(new IntVector2(int.MinValue, int.MinValue), DoorOrientation.Horizontal);
				_isPressed = true;
				return true;
			}
			return false;
		}
		return false;
	}
}
