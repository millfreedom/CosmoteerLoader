using System;
using Cosmoteer.Data;
using Cosmoteer.Ships.Doors;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Blueprints;

/// <summary>
/// Stores the data necessary to save a single door in a ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal record struct DoorSaveData
{
	[Serialize(Optional = true, AlternateAliases = new string[] { "IDString" })]
	public ID<DoorRules>? ID;

	[Serialize(Alias = "")]
	public DoorLocation Location;

	/// <summary>
	/// Creates a new DoorSaveData for the specified door.
	/// </summary>
	public DoorSaveData(CommonBaseDoor door)
	{
		if (door == null)
		{
			throw new ArgumentNullException("door");
		}
		ID = door.Rules.ID;
		Location = door.Location;
	}

	/// <summary>
	/// Creates a new DoorSaveData from the specified DoorInfo.
	/// </summary>
	public DoorSaveData(DoorInfo di)
	{
		ID = di.Rules.ID;
		Location = di.Location;
	}
}
