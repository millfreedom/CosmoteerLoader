using System;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Repairs;

/// <summary>
/// Tracks all of the destroyed doors for a single ship.
/// </summary>
internal class DestroyedDoorsManager : CommonBaseDoorsManager<DestroyedDoor, DestroyedPart>
{
	/// <summary>
	/// Creates a new destroyed doors manager component.
	/// </summary>
	public DestroyedDoorsManager(Ship ship)
		: base(ship, (CommonBasePartsManager<DestroyedPart>)ship.DestroyedParts)
	{
	}

	/// <summary>
	/// Writes the current state of the ship's destroyed doors to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.WriteToPath("DestroyedDoors", GetSaveData());
	}

	/// <summary>
	/// Reads the current state of the ship's destroyed doors from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		DoorSaveData[] saveData = reader.ReadFromPath<DoorSaveData[]>("DestroyedDoors");
		DoorSaveData[] array = saveData;
		for (int i = 0; i < array.Length; i++)
		{
			DoorSaveData dsd = array[i];
			DoorRules doorRules = (dsd.ID.HasValue ? Ship.Rules.DoorsByID[dsd.ID.Value] : Ship.Rules.DefaultDoor);
			if (doorRules != null)
			{
				CreateDestroyedDoor(doorRules, dsd.Location);
			}
		}
	}

	/// <summary>
	/// Creates and adds a new destroyed door at the specified location.
	/// </summary>
	public DestroyedDoor CreateDestroyedDoor(DoorRules rules, DoorLocation loc)
	{
		DestroyedDoor door = new DestroyedDoor(rules, loc);
		AddDestroyedDoor(door);
		return door;
	}

	/// <summary>
	/// Adds a new destroyed door at the specified location.
	/// </summary>
	/// <returns>The object that manages the added door.</returns>
	public void AddDestroyedDoor(DestroyedDoor door)
	{
		if (door == null)
		{
			throw new ArgumentNullException("door");
		}
		AddDoor(door);
	}

	/// <summary>
	/// Removes the specified destroyed door from the ship.
	/// </summary>
	public void RemoveDestroyedDoor(DestroyedDoor door)
	{
		RemoveDoor(door);
	}

	/// <summary>
	/// Removes all destroyed doors from the ship.
	/// </summary>
	public void Clear()
	{
		while (Count > 0)
		{
			RemoveDestroyedDoor(GetAnyDoor());
		}
	}
}
