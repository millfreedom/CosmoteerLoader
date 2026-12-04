using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Crew.Pathing;
using Cosmoteer.Ships.Doors;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Generators.Ships.Stages;

/// <summary>
/// Adds additional doors to locations where a door would significantly
/// reduce the travel distance between two sides of the wall.
/// </summary>
internal class PlaceDoorsStage : GeneratorStage
{
	/// <summary>
	/// The type of part to place.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public ID<DoorRules> Door;

	/// <summary>
	/// If the distance between two sides of the wall are greater than
	/// this number, then a door will be added to the wall.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	[Ranged(2.0, 20.0, HasSlider = true, SliderInterval = 1.0)]
	public int MinTravelDistance = 16;

	/// <summary>
	/// Creates a new PlaceDoorsStage.
	/// </summary>
	public PlaceDoorsStage()
	{
		Door = (Generator.ShipRules.DefaultDoor ?? throw new Exception("Ship has no default door type.")).ID;
	}

	/// <summary>
	/// Reads a new PlaceDoorsStage from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected PlaceDoorsStage(GenericSerialReader reader)
		: base(reader)
	{
		if (Door == default(ID<DoorRules>))
		{
			Door = (Generator.ShipRules.DefaultDoor ?? throw new Exception("Ship has no default door type.")).ID;
		}
	}

	/// <summary>
	/// Given the specified current ship, returns a list of commands to execute on the ship.
	/// </summary>
	public override IEnumerable<GeneratorCommand> Generate(Ship currentShip, Rand rand)
	{
		foreach (IntVector2 cell in currentShip.Parts.BoundingRect.Value)
		{
			currentShip.PathContiguity.UpdateContiguity();
			DoorLocation doorLoc1 = new DoorLocation(cell, DoorOrientation.Horizontal);
			if (ShouldAddDoorAt(currentShip, doorLoc1))
			{
				yield return AddDoor(Door, doorLoc1);
			}
			currentShip.PathContiguity.UpdateContiguity();
			DoorLocation doorLoc2 = new DoorLocation(cell, DoorOrientation.Vertical);
			if (ShouldAddDoorAt(currentShip, doorLoc2))
			{
				yield return AddDoor(Door, doorLoc2);
			}
		}
	}

	/// <summary>
	/// Returns whether a door should be added at the specified location.
	/// </summary>
	private bool ShouldAddDoorAt(Ship ship, DoorLocation doorLoc)
	{
		if (!ship.Doors.CanAddDoorAt(doorLoc))
		{
			return false;
		}
		CrewPath path = ship.Paths.FindPath(doorLoc.Cell, doorLoc.OppositeCell, useTraffic: false);
		if (path != null)
		{
			return path.TotalLength >= (float)MinTravelDistance;
		}
		return true;
	}
}
