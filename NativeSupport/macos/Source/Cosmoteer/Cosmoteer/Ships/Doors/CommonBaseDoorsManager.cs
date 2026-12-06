using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Crew;
using Cosmoteer.Ships.Parts;
using Halfling.Geometry;
using Halfling.Pooling;

namespace Cosmoteer.Ships.Doors;

/// <summary>
/// The base class for a collection of doors.
/// </summary>
internal abstract class CommonBaseDoorsManager<TDoor, TPart> : SimpleShipComponent, IEnumerable<TDoor>, IEnumerable where TDoor : CommonBaseDoor where TPart : CommonBasePart
{
	/// <summary>
	/// Contains methods of CommonBaseDoor that should only be called by CommonBaseDoorsManager.
	/// </summary>
	public interface ICommonBaseDoorMembers
	{
		/// <summary>
		/// Gets or sets the ship that contains this door.
		/// </summary>
		Ship? Ship { set; }
	}

	private readonly CommonBasePartsManager<TPart> _parts;

	private readonly Dictionary<DoorLocation, TDoor> _doors = new Dictionary<DoorLocation, TDoor>();

	/// <summary>
	/// Gets the total number of doors on the ship.
	/// </summary>
	public int Count => _doors.Count;

	/// <summary>
	/// Gets the total value of all doors currently on the ship.
	/// </summary>
	public int TotalMoneyValue { get; private set; }

	/// <summary>
	/// Gets the Door object representing the door at the specified location.
	/// </summary>
	public TDoor? this[DoorLocation doorLoc]
	{
		get
		{
			if (_doors.TryGetValue(doorLoc, out var ret))
			{
				return ret;
			}
			return null;
		}
	}

	/// <summary>
	/// Invoked immediately before a door is added to the ship.
	/// </summary>
	public event Action<TDoor>? DoorAdding;

	/// <summary>
	/// Invoked immediately after a door is added to the ship.
	/// </summary>
	public event Action<TDoor>? DoorAdded;

	/// <summary>
	/// Invoked immediately before a door is removed from the ship.
	/// </summary>
	public event Action<TDoor>? DoorRemoving;

	/// <summary>
	/// Invoked immediately after a door is removed from the ship.
	/// </summary>
	public event Action<TDoor>? DoorRemoved;

	/// <summary>
	/// Invoked immediately before a door is added or removed from the ship.
	/// </summary>
	public event EventHandler<EventArgs>? DoorsChanging;

	/// <summary>
	/// Invoked immediately after a door is added or removed from the ship.
	/// </summary>
	public event EventHandler<EventArgs>? DoorsChanged;

	/// <summary>
	/// Initializes a new doors manager component.
	/// </summary>
	protected CommonBaseDoorsManager(Ship ship, CommonBasePartsManager<TPart> parts)
		: base(ship)
	{
		if (parts == null)
		{
			throw new ArgumentNullException("parts");
		}
		_parts = parts;
	}

	/// <summary>
	/// Returns an array of DoorSaveData objects to save for each door.
	/// </summary>
	public DoorSaveData[] GetSaveData()
	{
		DoorSaveData[] ret = new DoorSaveData[Count];
		int i = 0;
		using IEnumerator<TDoor> enumerator = GetEnumerator();
		while (enumerator.MoveNext())
		{
			TDoor door = enumerator.Current;
			ret[i++] = new DoorSaveData(door);
		}
		return ret;
	}

	/// <summary>
	/// Returns whether it is currently possible to add a door at the specified location.
	/// </summary>
	public virtual bool CanAddDoorAt(DoorLocation doorLoc, bool allowOverwrite = false)
	{
		if (!allowOverwrite && HasDoorAt(doorLoc))
		{
			return false;
		}
		TPart part1 = _parts[doorLoc.Cell];
		TPart part2 = _parts[doorLoc.OppositeCell];
		return PartRules.AllowsDoorBetween(doorLoc, part1?.Rules, part1?.Location ?? IntVector2.Zero, part1?.Rotation ?? 0, part1?.FlipX ?? false, part2?.Rules, part2?.Location ?? IntVector2.Zero, part2?.Rotation ?? 0, part2?.FlipX ?? false);
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the ship's doors.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the ship's doors.
	/// </summary>
	public IEnumerator<TDoor> GetEnumerator()
	{
		return _doors.Values.GetEnumerator();
	}

	/// <summary>
	/// Returns a single door on the ship, or throws an exception if there are no doors.
	/// </summary>
	public TDoor GetAnyDoor()
	{
		return _doors.Values.First();
	}

	/// <summary>
	/// Returns whether this manager contains the specified door.
	/// </summary>
	public bool HasDoor(TDoor door)
	{
		if (door == null)
		{
			throw new ArgumentNullException("door");
		}
		if (_doors.TryGetValue(door.Location, out var ourDoor))
		{
			return ourDoor == door;
		}
		return false;
	}

	/// <summary>
	/// Returns whether there exists a door at the specified location.
	/// </summary>
	public bool HasDoorAt(DoorLocation doorLoc, Predicate<TDoor>? condition = null)
	{
		if (_doors.TryGetValue(doorLoc, out var door))
		{
			return condition?.Invoke(door) ?? true;
		}
		return false;
	}

	/// <summary>
	/// Returns whether there exists a door bordering the specified cell in the specified direction.
	/// </summary>
	public bool HasDoorAt(IntVector2 cell, TravelDirection dir, Predicate<TDoor>? condition = null)
	{
		return dir switch
		{
			TravelDirection.Left => HasDoorAt(new DoorLocation(cell, DoorOrientation.Vertical), condition), 
			TravelDirection.Up => HasDoorAt(new DoorLocation(cell, DoorOrientation.Horizontal), condition), 
			TravelDirection.Right => HasDoorAt(new DoorLocation(new IntVector2(cell.X + 1, cell.Y), DoorOrientation.Vertical), condition), 
			TravelDirection.Down => HasDoorAt(new DoorLocation(new IntVector2(cell.X, cell.Y + 1), DoorOrientation.Horizontal), condition), 
			_ => false, 
		};
	}

	/// <summary>
	/// Returns the existing door that matches the specified rules and location.
	/// If no such existing door exactly matches, returns null.
	/// </summary>
	public TDoor? GetExactDoor(DoorRules rules, DoorLocation loc)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		TDoor door = this[loc];
		if (door != null && door.Rules == rules)
		{
			return door;
		}
		return null;
	}

	/// <summary>
	/// Returns the existing door that matches the specified DoorInfo.
	/// If no such existing door exactly matches, returns null.
	/// </summary>
	public TDoor? GetExactDoor(DoorInfo di)
	{
		TDoor door = this[di.Location];
		if (door != null && door.Rules == di.Rules)
		{
			return door;
		}
		return null;
	}

	/// <summary>
	/// Returns the door that matches the specified door, or null if there is no match.
	/// </summary>
	public TDoor? GetMatchingDoor(CommonBaseDoor door)
	{
		return GetExactDoor(door.Rules, door.Location);
	}

	/// <summary>
	/// Returns the door, if any, that is currently under the specified world-relative point.
	/// </summary>
	public TDoor? GetDoorUnderWorldPoint(Vector2 worldPoint)
	{
		return GetDoorUnderShipPoint(Ship.TransformPointFromWorld(worldPoint));
	}

	/// <summary>
	/// Returns the door, if any, that is currently under the specified ship-relative point.
	/// </summary>
	public TDoor? GetDoorUnderShipPoint(Vector2 shipPoint)
	{
		IntVector2 cell = Cosmoteer.Ships.Ship.GetCellFromShipLoc(shipPoint);
		float closestDist = 0.3f;
		TDoor closestDoor = null;
		float distToLeft = shipPoint.X - (float)cell.X;
		if (distToLeft < closestDist)
		{
			TDoor leftDoor = this[new DoorLocation(cell, DoorOrientation.Vertical)];
			if (leftDoor != null)
			{
				closestDist = distToLeft;
				closestDoor = leftDoor;
			}
		}
		float distToTop = shipPoint.Y - (float)cell.Y;
		if (distToTop < closestDist)
		{
			TDoor rightDoor = this[new DoorLocation(cell, DoorOrientation.Horizontal)];
			if (rightDoor != null)
			{
				closestDist = distToTop;
				closestDoor = rightDoor;
			}
		}
		float distToRight = (float)(cell.X + 1) - shipPoint.X;
		if (distToRight < closestDist)
		{
			TDoor rightDoor2 = this[new DoorLocation(new IntVector2(cell.X + 1, cell.Y), DoorOrientation.Vertical)];
			if (rightDoor2 != null)
			{
				closestDist = distToRight;
				closestDoor = rightDoor2;
			}
		}
		float distToBottom = (float)(cell.Y + 1) - shipPoint.Y;
		if (distToBottom < closestDist)
		{
			TDoor bottomDoor = this[new DoorLocation(new IntVector2(cell.X, cell.Y + 1), DoorOrientation.Horizontal)];
			if (bottomDoor != null)
			{
				closestDist = distToBottom;
				closestDoor = bottomDoor;
			}
		}
		return closestDoor;
	}

	/// <summary>
	/// Returns the doors that mirror the specified door depending on the current mirror settings.
	/// </summary>
	public IEnumerable<TDoor> GetMirroredDoors(TDoor door, MirrorClass mirrorClass, bool allowDuplicates = false)
	{
		if (door == null)
		{
			throw new ArgumentNullException("door");
		}
		foreach (var mirroredDoorsAxis in GetMirroredDoorsAxes(door, mirrorClass, allowDuplicates))
		{
			yield return mirroredDoorsAxis.Door;
		}
	}

	/// <summary>
	/// Returns the doors that mirror the specified door depending on the current mirror settings.
	/// </summary>
	public IEnumerable<(TDoor Door, MirrorAxis Mirror)> GetMirroredDoorsAxes(TDoor door, MirrorClass mirrorClass, bool allowDuplicates = false)
	{
		if (door == null)
		{
			throw new ArgumentNullException("door");
		}
		if (!Ship.Metadata.GetMirrorEnabled(mirrorClass))
		{
			yield break;
		}
		using TempHashSet<(DoorInfo, MirrorAxis)> mirroredDoors = TempHashSet<(DoorInfo, MirrorAxis)>.Alloc();
		mirroredDoors.Add((door, (MirrorAxis)0));
		using TempHashSet<DoorInfo> returnedDoors = (allowDuplicates ? null : TempHashSet<DoorInfo>.Alloc());
		returnedDoors?.Add(door);
		MirrorAxis axes = Ship.Metadata.GetMirrorAxis(mirrorClass);
		if ((axes & MirrorAxis.Vertical) != 0)
		{
			using TempList<(DoorInfo, MirrorAxis)> toMirror = TempList<(DoorInfo, MirrorAxis)>.Alloc(mirroredDoors);
			foreach (var item in toMirror)
			{
				DoorInfo di = item.Item1;
				MirrorAxis axis = item.Item2;
				DoorInfo diX = di.MirrorX(Ship.Metadata.GetCenterlineX(mirrorClass));
				MirrorAxis newAxis = axis | MirrorAxis.Vertical;
				mirroredDoors.Add((diX, newAxis));
				TDoor doorX = diX.GetDoor(this);
				if (doorX != null && (returnedDoors?.Add(doorX) ?? true))
				{
					yield return (Door: doorX, Mirror: newAxis);
				}
			}
		}
		if ((axes & MirrorAxis.Horizontal) != 0)
		{
			using TempList<(DoorInfo, MirrorAxis)> toMirror = TempList<(DoorInfo, MirrorAxis)>.Alloc(mirroredDoors);
			foreach (var item2 in toMirror)
			{
				DoorInfo di2 = item2.Item1;
				MirrorAxis axis2 = item2.Item2;
				DoorInfo diY = di2.MirrorY(Ship.Metadata.GetCenterlineY(mirrorClass));
				MirrorAxis newAxis2 = axis2 | MirrorAxis.Horizontal;
				mirroredDoors.Add((diY, newAxis2));
				TDoor doorY = diY.GetDoor(this);
				if (doorY != null && (returnedDoors?.Add(doorY) ?? true))
				{
					yield return (Door: doorY, Mirror: newAxis2);
				}
			}
		}
		if ((axes & MirrorAxis.DiagonalNESW) != 0)
		{
			using TempList<(DoorInfo, MirrorAxis)> toMirror = TempList<(DoorInfo, MirrorAxis)>.Alloc(mirroredDoors);
			foreach (var item3 in toMirror)
			{
				DoorInfo di3 = item3.Item1;
				MirrorAxis axis3 = item3.Item2;
				DoorInfo diNESW = di3.MirrorNESW(Ship.Metadata.GetCenterlineNESW(mirrorClass));
				MirrorAxis newAxis3 = axis3 | MirrorAxis.DiagonalNESW;
				mirroredDoors.Add((diNESW, newAxis3));
				TDoor doorNESW = diNESW.GetDoor(this);
				if (doorNESW != null && (returnedDoors?.Add(doorNESW) ?? true))
				{
					yield return (Door: doorNESW, Mirror: newAxis3);
				}
			}
		}
		if ((axes & MirrorAxis.DiagonalNWSE) == 0)
		{
			yield break;
		}
		using TempList<(DoorInfo, MirrorAxis)> nwseItems = TempList<(DoorInfo, MirrorAxis)>.Alloc(mirroredDoors);
		foreach (var item4 in nwseItems)
		{
			DoorInfo di4 = item4.Item1;
			MirrorAxis axis4 = item4.Item2;
			DoorInfo diNWSE = di4.MirrorNWSE(Ship.Metadata.GetCenterlineNWSE(mirrorClass));
			MirrorAxis newAxis4 = axis4 | MirrorAxis.DiagonalNWSE;
			mirroredDoors.Add((diNWSE, newAxis4));
			TDoor doorNWSE = diNWSE.GetDoor(this);
			if (doorNWSE != null && (returnedDoors?.Add(doorNWSE) ?? true))
			{
				yield return (Door: doorNWSE, Mirror: newAxis4);
			}
		}
	}

	/// <summary>
	/// Adds a new door at the specified location.
	/// </summary>
	protected void AddDoor(TDoor door, Action? onAddedBeforeEvents = null)
	{
		if (door == null)
		{
			throw new ArgumentNullException("door");
		}
		if (door.Ship != null)
		{
			throw new InvalidOperationException("The specified door already belongs to a ship.");
		}
		DoorAdding?.Invoke(door);
		DoorsChanging?.Invoke(this, EventArgs.Empty);
		_doors.Add(door.Location, door);
		((CommonBaseDoorsManager<CommonBaseDoor, CommonBasePart>.ICommonBaseDoorMembers)door).Ship = Ship;
		TotalMoneyValue += door.Rules.Cost;
		onAddedBeforeEvents?.Invoke();
		DoorAdded?.Invoke(door);
		DoorsChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Removes the specified door from the ship.
	/// </summary>
	protected void RemoveDoor(TDoor door, Action? onRemovedBeforeEvents = null)
	{
		if (door == null)
		{
			throw new ArgumentNullException("door");
		}
		if (door.Ship != Ship)
		{
			throw new InvalidOperationException("The specified door does not belong to the ship.");
		}
		DoorRemoving?.Invoke(door);
		DoorsChanging?.Invoke(this, EventArgs.Empty);
		TotalMoneyValue -= door.Rules.Cost;
		((CommonBaseDoorsManager<CommonBaseDoor, CommonBasePart>.ICommonBaseDoorMembers)door).Ship = null;
		_doors.Remove(door.Location);
		onRemovedBeforeEvents?.Invoke();
		DoorRemoved?.Invoke(door);
		DoorsChanged?.Invoke(this, EventArgs.Empty);
	}
}
