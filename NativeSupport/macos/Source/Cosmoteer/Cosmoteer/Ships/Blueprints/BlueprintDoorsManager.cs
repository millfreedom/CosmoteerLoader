using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships.Construction;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Repairs;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Blueprints;

/// <summary>
/// Manages all of the blueprint doors for a single ship.
/// </summary>
internal class BlueprintDoorsManager : CommonBaseDoorsManager<BlueprintDoor, BlueprintPart>
{
	/// <summary>
	/// Contains methods of BlueprintDoor that should only be called by BlueprintDoorsManager.
	/// </summary>
	public interface IBlueprintDoorMembers
	{
		/// <summary>
		/// Should be called ONLY BY THE BLUEPRINT PARTS MANAGER to update the IsValid property.
		/// </summary>
		void UpdateValidity(Ship ship);

		/// <summary>
		/// Sets this door to valid.
		/// </summary>
		void ClearInvalidity();
	}

	private readonly HashSet<BlueprintDoor> _doorsNeedingValidityUpdate = new HashSet<BlueprintDoor>();

	private readonly HashSet<BlueprintDoor> _invalidDoors = new HashSet<BlueprintDoor>();

	private readonly HashSet<BlueprintDoor> _unmatchedDoors = new HashSet<BlueprintDoor>();

	/// <summary>
	/// This property will be set after calling UpdateValidity.
	/// It tells whether the blueprints are currently valid.
	/// </summary>
	public bool IsValid => _invalidDoors.Count == 0;

	/// <summary>
	/// Gets all of the blueprint doors that are currently invalid due to placement rules.
	/// </summary>
	public IReadOnlySet<BlueprintDoor> InvalidDoors => _invalidDoors;

	/// <summary>
	/// Gets all of the blueprint doors that do not have a matching physical door.
	/// </summary>
	public IReadOnlySet<BlueprintDoor> UnmatchedDoors => _unmatchedDoors;

	/// <summary>
	/// Gets whether the ship's blueprint doors and physical doors are of an identical configuration.
	/// </summary>
	public bool MatchesPhysical
	{
		get
		{
			if (_unmatchedDoors.Count == 0)
			{
				return Ship.Doors.UnmatchedDoors.Count == 0;
			}
			return false;
		}
	}

	/// <summary>
	/// Creates a new blueprint doors manager component.
	/// </summary>
	public BlueprintDoorsManager(Ship ship)
		: base(ship, (CommonBasePartsManager<BlueprintPart>)ship.BlueprintParts)
	{
		ship.ComponentsCreated += OnShipComponentsCreated;
		DoorAdded += OnBlueprintDoorAdded;
		DoorRemoving += OnBlueprintDoorRemoving;
	}

	/// <summary>
	/// Loads the specified DoorSaveData array as new doors into the ship.
	/// </summary>
	public void LoadSaveData(DoorSaveData[] saveData, IntVector2 offset = default(IntVector2))
	{
		if (saveData == null)
		{
			throw new ArgumentNullException("saveData");
		}
		for (int i = 0; i < saveData.Length; i++)
		{
			DoorSaveData dsd = saveData[i];
			DoorLocation offsetLoc = new DoorLocation(dsd.Location.Cell + offset, dsd.Location.Orientation);
			if (CanAddDoorAt(offsetLoc))
			{
				ID<DoorRules> id = dsd.ID ?? Ship.Rules.DefaultDoorID;
				if (Ship.Rules.DoorsByID.TryGetValue(id, out DoorRules doorRules))
				{
					CreateBlueprintDoor(doorRules, offsetLoc);
				}
			}
		}
	}

	/// <summary>
	/// Writes the current state of the ship's doors to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.WriteToPath("BlueprintDoors", GetSaveData());
	}

	/// <summary>
	/// Reads the current state of the ship's doors from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		DoorSaveData[] saveData = reader.ReadFromPath<DoorSaveData[]>("BlueprintDoors");
		LoadSaveData(saveData);
	}

	/// <summary>
	/// Returns whether it is currently possible to add a door at the specified location.
	/// </summary>
	public override bool CanAddDoorAt(DoorLocation doorLoc, bool allowOverwrite = false)
	{
		return CanAddDoorAt(doorLoc, allowOverwrite);
	}

	/// <summary>
	/// Returns whether it is currently possible to add a door at the specified location.
	/// </summary>
	public bool CanAddDoorAt(DoorLocation doorLoc, bool allowOverwrite = false, bool checkMaxDoors = true, bool checkDestroyed = false)
	{
		if (!base.CanAddDoorAt(doorLoc, allowOverwrite))
		{
			return false;
		}
		if (checkDestroyed)
		{
			if (Ship.DestroyedParts[doorLoc.Cell] != null)
			{
				return false;
			}
			if (Ship.DestroyedParts[doorLoc.OppositeCell] != null)
			{
				return false;
			}
		}
		if (checkMaxDoors)
		{
			BlueprintPart part1 = Ship.BlueprintParts[doorLoc.Cell];
			BlueprintPart part2 = Ship.BlueprintParts[doorLoc.OppositeCell];
			if (part1 != null && CountBordering(part1) >= part1.Rules.MaxDoors)
			{
				return false;
			}
			if (part2 != null && CountBordering(part2) >= part2.Rules.MaxDoors)
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Creates and adds a new blueprint door at the specified location.
	/// </summary>
	/// <param name="force">Will add the blueprint door even if is illegal.</param>
	public BlueprintDoor CreateBlueprintDoor(DoorRules rules, DoorLocation loc, bool force = false)
	{
		BlueprintDoor door = new BlueprintDoor(rules, loc);
		AddBlueprintDoor(door, force);
		return door;
	}

	/// <summary>
	/// Adds a new door at the specified location.
	/// </summary>
	/// <param name="force">Will add the blueprint door even if is illegal.</param>
	/// <returns>The object that manages the added door.</returns>
	public void AddBlueprintDoor(BlueprintDoor door, bool force = false)
	{
		if (door == null)
		{
			throw new ArgumentNullException("door");
		}
		if (!force && !CanAddDoorAt(door.Location))
		{
			throw new InvalidOperationException("Attempting to build a door to a non-allowed location.");
		}
		AddDoor(door);
		((IBlueprintDoorMembers)door).ClearInvalidity();
		_doorsNeedingValidityUpdate.Add(door);
		if (Ship.OptionalBlueprintRenderer != null && Sim != null)
		{
			door.RefreshVisibility(Sim.Overlays.BlueprintGraphicsMode);
		}
		Ship.SetNeedsBlueprintValidityUpdate();
	}

	/// <summary>
	/// Removes the specified door from the ship.
	/// </summary>
	public void RemoveBlueprintDoor(BlueprintDoor door)
	{
		RemoveDoor(door);
		_doorsNeedingValidityUpdate.Remove(door);
		_invalidDoors.Remove(door);
		Ship.SetNeedsBlueprintValidityUpdate();
	}

	/// <summary>
	/// Removes all blueprint doors from the ship.
	/// </summary>
	public void Clear()
	{
		while (Count > 0)
		{
			RemoveBlueprintDoor(GetAnyDoor());
		}
	}

	/// <summary>
	/// Updates the IsValid property of each blueprint door depending on whether that door is currently valid for the blueprints.
	/// </summary>
	/// <returns>True if all blueprint doors are valid, otherwise false.</returns>
	public bool UpdateValidity()
	{
		Ship.BlueprintContiguity.UpdateContiguity();
		foreach (BlueprintDoor blueprintDoor in _doorsNeedingValidityUpdate)
		{
			((IBlueprintDoorMembers)blueprintDoor).UpdateValidity(Ship);
			if (blueprintDoor.IsValid)
			{
				_invalidDoors.Remove(blueprintDoor);
			}
			else
			{
				_invalidDoors.Add(blueprintDoor);
			}
		}
		_doorsNeedingValidityUpdate.Clear();
		return IsValid;
	}

	/// <summary>
	/// Flags the specified door as needing a validity update.
	/// </summary>
	public void FlagForValidityUpdate(BlueprintDoor door)
	{
		if (door == null)
		{
			throw new ArgumentNullException("door");
		}
		if (!HasDoor(door))
		{
			throw new InvalidOperationException("Can't flag a door for validity checking that is not added to this BlueprintDoorsManager.");
		}
		_doorsNeedingValidityUpdate.Add(door);
		Ship.SetNeedsBlueprintValidityUpdate();
	}

	/// <summary>
	/// Flags all doors as needing a validity update.
	/// </summary>
	public void FlagAllForValidityUpdate()
	{
		_doorsNeedingValidityUpdate.AddRange(this);
		Ship.SetNeedsBlueprintValidityUpdate();
	}

	/// <summary>
	/// Returns all of the locations at which a door could be added.
	/// </summary>
	public IEnumerable<DoorLocation> GetAllValidDoorLocations(bool checkMaxDoors = true, bool checkDestroyed = false)
	{
		foreach (BlueprintPart bp in Ship.BlueprintParts)
		{
			IntRect rect = bp.Rect;
			for (int x = rect.Left; x < rect.Right; x++)
			{
				DoorLocation dl = new DoorLocation(new IntVector2(x, rect.Top), DoorOrientation.Horizontal);
				if (CanAddDoorAt(dl, allowOverwrite: false, checkMaxDoors, checkDestroyed))
				{
					yield return dl;
				}
			}
			for (int x = rect.Top; x < rect.Bottom; x++)
			{
				DoorLocation dl2 = new DoorLocation(new IntVector2(rect.Left, x), DoorOrientation.Vertical);
				if (CanAddDoorAt(dl2, allowOverwrite: false, checkMaxDoors, checkDestroyed))
				{
					yield return dl2;
				}
			}
		}
	}

	/// <summary>
	/// Returns the number of blueprint doors that border the specified blueprint part.
	/// </summary>
	public int CountBordering(BlueprintPart part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		int count = 0;
		foreach (DoorLocation doorLoc in DoorsManager.GetAllDoorLocationsFor(part.Rect))
		{
			if (base[doorLoc] != null)
			{
				count++;
			}
		}
		return count;
	}

	/// <summary>
	/// Will be called when the ConstructionManager component for the ship is created.
	/// </summary>
	public void OnConstructionManagerCreated(ConstructionManager cm)
	{
		cm.DoorConstructionQueued += OnDoorConstructionQueued;
		cm.DoorConstructionUnqueued += OnDoorConstructionUnqueued;
		cm.DoorDeconstructionQueued += OnDoorDeconstructionQueued;
		cm.DoorDeconstructionUnqueued += OnDoorDeconstructionUnqueued;
	}

	/// <summary>
	/// Called after the ship's core components have been created.
	/// </summary>
	private void OnShipComponentsCreated(object? sender, EventArgs e)
	{
		Ship.Doors.DoorAdded += OnPhysicalDoorAdded;
		Ship.Doors.DoorRemoved += OnPhysicalDoorRemoved;
		Ship.DestroyedDoors.DoorAdded += OnDestroyedDoorAddedOrRemoved;
		Ship.DestroyedDoors.DoorRemoved += OnDestroyedDoorAddedOrRemoved;
	}

	/// <summary>
	/// Called when a physical door is added to the ship.
	/// </summary>
	private void OnPhysicalDoorAdded(Door door)
	{
		BlueprintDoor matching = GetMatchingDoor(door);
		if (matching != null)
		{
			ConstructionManager? optionalConstructionManager = Ship.OptionalConstructionManager;
			if (optionalConstructionManager == null || !optionalConstructionManager.IsDeconstructionQueued(door))
			{
				_unmatchedDoors.Remove(matching);
			}
			if (Ship.OptionalBlueprintRenderer != null && Sim != null)
			{
				matching.RefreshVisibility(Sim.Overlays.BlueprintGraphicsMode);
			}
		}
	}

	/// <summary>
	/// Called when a physical door is removed from the ship.
	/// </summary>
	private void OnPhysicalDoorRemoved(Door door)
	{
		BlueprintDoor matching = GetMatchingDoor(door);
		if (matching != null)
		{
			ConstructionManager? optionalConstructionManager = Ship.OptionalConstructionManager;
			if (optionalConstructionManager == null || !optionalConstructionManager.IsConstructionQueued(matching))
			{
				_unmatchedDoors.Add(matching);
			}
			if (Ship.OptionalBlueprintRenderer != null && Sim != null)
			{
				matching.RefreshVisibility(Sim.Overlays.BlueprintGraphicsMode);
			}
		}
	}

	/// <summary>
	/// Called when a destroyed door is added to or removed from the ship.
	/// </summary>
	private void OnDestroyedDoorAddedOrRemoved(DestroyedDoor door)
	{
		if (Ship.OptionalBlueprintRenderer != null && Sim != null)
		{
			GetMatchingDoor(door)?.RefreshVisibility(Sim.Overlays.BlueprintGraphicsMode);
		}
	}

	/// <summary>
	/// Called when a blueprint door is added to the blueprints.
	/// </summary>
	private void OnBlueprintDoorAdded(BlueprintDoor blueprintDoor)
	{
		Door matching = Ship.Doors.GetMatchingDoor(blueprintDoor);
		if (matching == null)
		{
			ConstructionManager? optionalConstructionManager = Ship.OptionalConstructionManager;
			if (optionalConstructionManager == null || !optionalConstructionManager.IsConstructionQueued(blueprintDoor))
			{
				_unmatchedDoors.Add(blueprintDoor);
			}
		}
		else
		{
			ConstructionManager? optionalConstructionManager2 = Ship.OptionalConstructionManager;
			if (optionalConstructionManager2 != null && optionalConstructionManager2.IsDeconstructionQueued(matching))
			{
				_unmatchedDoors.Add(blueprintDoor);
			}
		}
	}

	/// <summary>
	/// Called when a blueprint door is removed from the blueprints.
	/// </summary>
	private void OnBlueprintDoorRemoving(BlueprintDoor blueprintDoor)
	{
		_unmatchedDoors.Remove(blueprintDoor);
	}

	/// <summary>
	/// Called when construction of a door has been queued in the ConstructionManager.
	/// </summary>
	private void OnDoorConstructionQueued(QueuedDoorConstruction qdc)
	{
		BlueprintDoor door = GetExactDoor(qdc.Door);
		if (door != null)
		{
			_unmatchedDoors.Remove(door);
		}
	}

	/// <summary>
	/// Called when construction of a door has been removed from the ConstructionManager.
	/// </summary>
	private void OnDoorConstructionUnqueued(QueuedDoorConstruction qdc)
	{
		BlueprintDoor door = GetExactDoor(qdc.Door);
		if (door != null && door.MatchingPhysicalDoor == null)
		{
			_unmatchedDoors.Add(door);
		}
	}

	/// <summary>
	/// Called when deconstruction of a door has been queued in the ConstructionManager.
	/// </summary>
	private void OnDoorDeconstructionQueued(QueuedDoorDeconstruction qdd)
	{
		BlueprintDoor door = GetExactDoor(qdd.Door);
		if (door != null)
		{
			_unmatchedDoors.Add(door);
		}
	}

	/// <summary>
	/// Called when deconstruction of a door has been removed from the ConstructionManager.
	/// </summary>
	private void OnDoorDeconstructionUnqueued(QueuedDoorDeconstruction qdd)
	{
		BlueprintDoor door = GetExactDoor(qdd.Door);
		if (door != null)
		{
			_unmatchedDoors.Remove(door);
		}
	}
}
