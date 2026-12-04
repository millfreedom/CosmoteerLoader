using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Resources;
using Halfling.Geometry;

namespace Cosmoteer.Simulation.Stasis;

/// <summary>
/// Tracks the anticipated resource capacities for each storage tile on a to-be-spawned ship.
/// </summary>
internal class ResourceStorageCapacities
{
	public readonly List<(IntVector2 Part, ID<PartComponentRules> ComponentID, ID<ResourceRules> ResourceType, int Capacity)> RegularStorages = new List<(IntVector2, ID<PartComponentRules>, ID<ResourceRules>, int)>();

	public readonly List<(IntVector2 Cell, ID<ResourceRules> ResourceType)> TypedResourceGridCells = new List<(IntVector2, ID<ResourceRules>)>();

	public readonly List<(IntVector2 Cell, ID<ResourceRules>? PreferredResourceType)> FlexResourceGridCells = new List<(IntVector2, ID<ResourceRules>?)>();

	public readonly int Crew;

	/// <summary>
	/// Creates a new ResourceStorageCapacities that contains the resource storage capacities for the specified ship.
	/// </summary>
	public ResourceStorageCapacities(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		foreach (ResourceStorage storage in BaseResourceStorage.GetAllSuppliersOnShip(ship).OfType<ResourceStorage>())
		{
			RegularStorages.Add((storage.Part.Location, storage.Rules.ID, storage.ResourceType, storage.MaxResources));
		}
		foreach (TypedResourceGrid trg in TypedResourceGrid.GetAllOnShip(ship))
		{
			foreach (TypedResourceGrid.ResourceTile tile in trg)
			{
				TypedResourceGridCells.Add((tile.ShipCell, trg.ResourceType));
			}
		}
		foreach (FlexResourceGrid frg in FlexResourceGrid.GetAllOnShip(ship))
		{
			foreach (FlexResourceGrid.ResourceTile tile2 in frg)
			{
				FlexResourceGridCells.Add((tile2.ShipCell, tile2.PreferredResourceType.Confirmed));
			}
		}
		Crew = ship.Crew.TotalCrewCapacity;
	}
}
