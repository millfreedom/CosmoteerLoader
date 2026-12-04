using System;
using System.Collections.Generic;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Construction;
using Cosmoteer.Ships.Parts;
using Halfling.Geometry;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Doors;

/// <summary>
/// Manages all of the doors on a ship.
/// </summary>
internal class DoorsManager : CommonBaseDoorsManager<Door, Part>
{
	private readonly HashSet<Door> _unmatchedDoors = new HashSet<Door>();

	private readonly Dictionary<DoorLocation, Action<Door>> _doorAddHandlers = new Dictionary<DoorLocation, Action<Door>>();

	private readonly Dictionary<DoorLocation, Action<Door>> _doorRemoveHandlers = new Dictionary<DoorLocation, Action<Door>>();

	/// <summary>
	/// Gets all of the physical doors that do not have a matching blueprint door.
	/// </summary>
	public IReadOnlySet<Door> UnmatchedDoors => _unmatchedDoors;

	/// <summary>
	/// Gets whether the ship's physical doors are blueprint doors are of an identical configuration.
	/// </summary>
	public bool MatchesBlueprints
	{
		get
		{
			if (_unmatchedDoors.Count == 0)
			{
				return Ship.BlueprintDoors.UnmatchedDoors.Count == 0;
			}
			return false;
		}
	}

	/// <summary>
	/// Creates a new doors manager component.
	/// </summary>
	public DoorsManager(Ship ship)
		: base(ship, (CommonBasePartsManager<Part>)ship.Parts)
	{
		ship.ComponentsCreated += OnShipComponentsCreated;
		DoorAdded += OnPhysicalDoorAdded;
		DoorRemoving += OnPhysicalDoorRemoving;
	}

	/// <summary>
	/// Generates the integrity hash for the ship's doors.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		Count.GetIntegrityHash(iHash);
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
		writer.WriteToPath("Doors", new List<Door>(this));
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
		Door[] doors = reader.ReadFromPath<Door[]>("Doors");
		Door[] array = doors;
		foreach (Door door in array)
		{
			if (door != null && CanAddDoorAt(door.Location))
			{
				AddDoor(door);
			}
		}
	}

	/// <summary>
	/// Creates and adds a new door at the specified location.
	/// </summary>
	public Door CreateDoor(DoorRules rules, DoorLocation doorLoc, bool builtByPlayer = false, bool underConstruction = false)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		DoorFlags flags = DoorFlags.None;
		if (builtByPlayer)
		{
			flags |= DoorFlags.BuiltByPlayer;
		}
		if (underConstruction)
		{
			flags |= DoorFlags.UnderConstruction;
		}
		Door door = new Door(rules, doorLoc, flags);
		AddDoor(door);
		return door;
	}

	/// <summary>
	/// Adds the specified door to the ship.
	/// </summary>
	public void AddDoor(Door door)
	{
		AddDoor(door, null);
		if (_doorAddHandlers.TryGetValue(door.Location, out Action<Door> callback))
		{
			callback(door);
		}
	}

	/// <summary>
	/// Removes the specified door from the ship.
	/// </summary>
	/// <param name="destroyed">If true, the removed door will be added to the list of destroyed doors.</param>
	public void RemoveDoor(Door door, bool destroyed)
	{
		if (door == null)
		{
			throw new ArgumentNullException("door");
		}
		RemoveDoor(door);
		if (_doorRemoveHandlers.TryGetValue(door.Location, out Action<Door> callback))
		{
			callback(door);
		}
		if (destroyed && (Ship.Parts.HasPartAt(door.Location.Cell) || Ship.DestroyedParts.HasPartAt(door.Location.Cell)) && (Ship.Parts.HasPartAt(door.Location.OppositeCell) || Ship.DestroyedParts.HasPartAt(door.Location.OppositeCell)))
		{
			Ship.DestroyedDoors.CreateDestroyedDoor(door.Rules, door.Location);
		}
	}

	/// <summary>
	/// Registers a callback that will be called whenever a door is added to the specified location.
	/// </summary>
	public void RegisterDoorAddHandler(DoorLocation loc, Action<Door> callback)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		_doorAddHandlers.TryGetValue(loc, out Action<Door> curCallbacks);
		curCallbacks = (Action<Door>)Delegate.Combine(curCallbacks, callback);
		_doorAddHandlers[loc] = curCallbacks;
	}

	/// <summary>
	/// Unregisters a callback that will no longer be called whenever a door is added to the specified location.
	/// </summary>
	public void UnregisterDoorAddHandler(DoorLocation loc, Action<Door> callback)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		if (_doorAddHandlers.TryGetValue(loc, out Action<Door> curCallbacks))
		{
			curCallbacks = (Action<Door>)Delegate.Remove(curCallbacks, callback);
			if (curCallbacks != null)
			{
				_doorAddHandlers[loc] = curCallbacks;
			}
			else
			{
				_doorAddHandlers.Remove(loc);
			}
		}
	}

	/// <summary>
	/// Registers a callback that will be called whenever a part is removed from the specified location.
	/// </summary>
	public void RegisterDoorRemoveHandler(DoorLocation loc, Action<Door> callback)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		_doorRemoveHandlers.TryGetValue(loc, out Action<Door> curCallbacks);
		curCallbacks = (Action<Door>)Delegate.Combine(curCallbacks, callback);
		_doorRemoveHandlers[loc] = curCallbacks;
	}

	/// <summary>
	/// Unregisters a callback that will no longer be called whenever a door is removed from the specified location.
	/// </summary>
	public void UnregisterDoorRemoveHandler(DoorLocation loc, Action<Door> callback)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		if (_doorRemoveHandlers.TryGetValue(loc, out Action<Door> curCallbacks))
		{
			curCallbacks = (Action<Door>)Delegate.Remove(curCallbacks, callback);
			if (curCallbacks != null)
			{
				_doorRemoveHandlers[loc] = curCallbacks;
			}
			else
			{
				_doorRemoveHandlers.Remove(loc);
			}
		}
	}

	/// <summary>
	/// Will be called when the ConstructionManager component for the ship is created.
	/// </summary>
	public void OnConstructionManagerCreated(ConstructionManager cm)
	{
		cm.DoorDeconstructionQueued += OnDoorDeconstructionQueued;
		cm.DoorDeconstructionUnqueued += OnDoorDeconstructionUnqueued;
	}

	/// <summary>
	/// Returns all of the door locations surrounding the specified rect.
	/// </summary>
	public static IEnumerable<DoorLocation> GetAllDoorLocationsFor(IntRect rect)
	{
		for (int x = rect.Left; x < rect.Right; x++)
		{
			yield return new DoorLocation(new IntVector2(x, rect.Top), DoorOrientation.Horizontal);
			yield return new DoorLocation(new IntVector2(x, rect.Bottom), DoorOrientation.Horizontal);
		}
		for (int x = rect.Top; x < rect.Bottom; x++)
		{
			yield return new DoorLocation(new IntVector2(rect.Left, x), DoorOrientation.Vertical);
			yield return new DoorLocation(new IntVector2(rect.Right, x), DoorOrientation.Vertical);
		}
	}

	/// <summary>
	/// Called after the ship's core components have been created.
	/// </summary>
	private void OnShipComponentsCreated(object? sender, EventArgs e)
	{
		Ship.BlueprintDoors.DoorAdded += OnBlueprintDoorAdded;
		Ship.BlueprintDoors.DoorRemoving += OnBlueprintDoorRemoving;
	}

	/// <summary>
	/// Called when a blueprint door as added to the blueprints.
	/// </summary>
	private void OnBlueprintDoorAdded(BlueprintDoor blueprintDoor)
	{
		Door matching = GetMatchingDoor(blueprintDoor);
		if (matching != null)
		{
			_unmatchedDoors.Remove(matching);
		}
	}

	/// <summary>
	/// Called when a blueprint door is removed from the blueprints.
	/// </summary>
	private void OnBlueprintDoorRemoving(BlueprintDoor blueprintDoor)
	{
		Door matching = GetMatchingDoor(blueprintDoor);
		if (matching != null)
		{
			ConstructionManager? optionalConstructionManager = Ship.OptionalConstructionManager;
			if (optionalConstructionManager == null || !optionalConstructionManager.IsDeconstructionQueued(matching))
			{
				_unmatchedDoors.Add(matching);
			}
		}
	}

	/// <summary>
	/// Called when a physical door is added to the ship.
	/// </summary>
	private void OnPhysicalDoorAdded(Door door)
	{
		BlueprintDoor matching = Ship.BlueprintDoors.GetMatchingDoor(door);
		if (matching == null)
		{
			ConstructionManager? optionalConstructionManager = Ship.OptionalConstructionManager;
			if (optionalConstructionManager == null || !optionalConstructionManager.IsDeconstructionQueued(door))
			{
				_unmatchedDoors.Add(door);
			}
		}
	}

	/// <summary>
	/// Called when a physical door is removed from the ship.
	/// </summary>
	private void OnPhysicalDoorRemoving(Door door)
	{
		_unmatchedDoors.Remove(door);
	}

	/// <summary>
	/// Called when deconstruction of a door has been queued in the ConstructionManager.
	/// </summary>
	private void OnDoorDeconstructionQueued(QueuedDoorDeconstruction qdd)
	{
		Door door = GetExactDoor(qdd.Door);
		if (door != null)
		{
			_unmatchedDoors.Remove(door);
		}
	}

	/// <summary>
	/// Called when deconstruction of a door has been removed from the ConstructionManager.
	/// </summary>
	private void OnDoorDeconstructionUnqueued(QueuedDoorDeconstruction qdd)
	{
		Door door = GetExactDoor(qdd.Door);
		if (door != null && door.MatchingBlueprintDoor == null)
		{
			_unmatchedDoors.Add(door);
		}
	}
}
