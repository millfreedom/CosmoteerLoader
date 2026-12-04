using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Modes.Career.TradeRoutes;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Stasis;
using Halfling;
using Halfling.Geometry;

namespace Cosmoteer.Ships;

/// <summary>
/// Represents either a Ship object or its corresponding StasisSpawner.
/// </summary>
internal readonly record struct MetaShip
{
	/// <summary>
	/// Gets the physical Ship.
	/// </summary>
	public Ship? Ship { get; }

	/// <summary>
	/// Gets the StasisSpawner that will spawn the ship.
	/// </summary>
	public StasisSpawner? Spawner { get; }

	/// <summary>
	/// Gets the unique ObjectID for the ship.
	/// </summary>
	public ObjectID UniqueID => Ship?.UniqueID ?? Spawner.ReservedObjectID;

	/// <summary>
	/// Gets the world-relative center of the ship.
	/// </summary>
	public Vector2 DetWorldCenter => Ship?.DetWorldCenter ?? Spawner.Location;

	/// <summary>
	/// Gets the world-relative bounding circle of the ship.
	/// This will have a radius of zero if the ship is in stasis.
	/// </summary>
	public Circle DetWorldBoundingCircle => Ship?.DetWorldBoundingCircle ?? new Circle(Spawner.Location, 0f);

	/// <summary>
	/// Gets the player index of the ship.
	/// </summary>
	public int PlayerIndex
	{
		get
		{
			return Ship?.Metadata.PlayerIndex ?? Spawner.ObjectAllegiance;
		}
		set
		{
			if (Ship != null)
			{
				Ship.Metadata.PlayerIndex = value;
			}
			else
			{
				Spawner.ObjectAllegiance = value;
			}
		}
	}

	/// <summary>
	/// Gets whether the ship is significant. This will always be true when in stasis.
	/// </summary>
	public bool IsSignificant => Ship?.IsSignificant ?? true;

	/// <summary>
	/// Gets the number of crew on the ship.
	/// </summary>
	public int CrewCount => Ship?.Crew.Assigned.Count ?? ((Spawner as StasisShipSpawner)?.ResourcesMemory?.CrewCount).GetValueOrDefault();

	/// <summary>
	/// Gets the ship's total crew capacity.
	/// </summary>
	public int CrewCapacity => Ship?.Crew.TotalCrewCapacity ?? ((Spawner as StasisShipSpawner)?.ResourcesMemory?.CrewCapacity).GetValueOrDefault();

	/// <summary>
	/// Gets the ship's remaining crew capacity.
	/// </summary>
	public int RemainingCrewCapacity => CrewCapacity - CrewCount;

	/// <summary>
	/// Initializes a MetaShip for the specified Ship.
	/// </summary>
	public MetaShip(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		Ship = ship;
		Spawner = null;
	}

	/// <summary>
	/// Initializes a MetaShip for the specified StasisSpawner.
	/// </summary>
	public MetaShip(StasisSpawner spawner)
	{
		if (spawner == null)
		{
			throw new ArgumentNullException("spawner");
		}
		Ship = null;
		Spawner = spawner;
	}

	/// <summary>
	/// Returns the MetaShip in the specified sim that matches the specified ID, or null if it doesn't exist.
	/// </summary>
	public static MetaShip? GetInSim(SimRoot sim, ObjectID id)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		Ship ship = sim.Ships[id];
		if (ship != null)
		{
			return new MetaShip(ship);
		}
		StasisSpawner spawner = sim.Stasis[id];
		if (spawner != null)
		{
			return new MetaShip(spawner);
		}
		return null;
	}

	/// <summary>
	/// Returns the MetaShip in the specified sim that matches the specified ID, or null if it doesn't exist.
	/// </summary>
	public static MetaShip? GetInSim(SimRoot sim, ObjectID? id)
	{
		if (id.HasValue)
		{
			ObjectID oid = id.GetValueOrDefault();
			return GetInSim(sim, oid);
		}
		return null;
	}

	/// <summary>
	/// Returns whether this ship exists within the specified simulation.
	/// </summary>
	public bool ExistsInSim(SimRoot sim)
	{
		if (Ship != null)
		{
			return Ship.ExistsInSim(sim);
		}
		return sim.Stasis[Spawner.ReservedObjectID] == Spawner;
	}

	/// <summary>
	/// Adds the specified amount of resources to the ship or spawner.
	/// </summary>
	/// <returns>The amount of resources actually added, which may be less than the amount requested.</returns>
	public int AddResources(ID<ResourceRules> resourceType, int amount)
	{
		if (Ship != null)
		{
			return Ship.Resources.AddResources(resourceType, amount);
		}
		return ((Spawner as StasisShipSpawner)?.ResourcesMemory?.AddResources(resourceType, amount)).GetValueOrDefault();
	}

	/// <summary>
	/// Removes the specified amount of resources from the ship or spawner.
	/// </summary>
	/// <returns>The amount of resources actually removed, which may be less than the amount requested.</returns>
	public int RemoveResources(ID<ResourceRules> resourceType, int amount)
	{
		if (Ship != null)
		{
			return Ship.Resources.RemoveResources(resourceType, amount);
		}
		return ((Spawner as StasisShipSpawner)?.ResourcesMemory?.RemoveResources(resourceType, amount)).GetValueOrDefault();
	}

	/// <summary>
	/// Fills the specified dictionaries with the total amount of each resource type and capacity stored by the ship.
	/// </summary>
	public void GetTotalTradeResources(TradeRoutesRules rules, Dictionary<ID<ResourceRules>, int> resources, Dictionary<ID<ResourceRules>, int> capacities)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		if (resources == null)
		{
			throw new ArgumentNullException("resources");
		}
		if (capacities == null)
		{
			throw new ArgumentNullException("capacities");
		}
		if (Ship != null)
		{
			capacities.Add(default, Ship.Resources.GetCapacityTotal(null));
			StationResourceRules[] stationResourceTradeDeltas = rules.StationResourceTradeDeltas;
			foreach (StationResourceRules srr in stationResourceTradeDeltas)
			{
				resources.Add(srr.ResourceType, Ship.Resources.GetResourceTotal(srr.ResourceType, includeStored: true, includeCarried: false, includeOffShipCarried: false, includeAnticipatedDeliveries: false, includeAnticipatedPickups: true));
				capacities.Add(srr.ResourceType, Ship.Resources.GetCapacityTotal(srr.ResourceType, includeImplicit: false, includeUntyped: false));
			}
		}
		else
		{
			(Spawner as StasisShipSpawner)?.ResourcesMemory?.GetTotalResources(resources, capacities);
		}
	}

	/// <summary>
	/// Fills the specified dictionaries with the total amount of typed tiles.
	/// </summary>
	public void GetTypedTiles(Dictionary<ID<ResourceRules>, int> typedTiles)
	{
		if (typedTiles == null)
		{
			throw new ArgumentNullException("typedTiles");
		}
		if (Ship != null)
		{
			foreach (FlexResourceGrid frg in FlexResourceGrid.GetAllOnShip(Ship))
			{
				foreach (FlexResourceGrid.ResourceTile tile in frg)
				{
					if (tile.PreferredResourceType.Confirmed.HasValue)
					{
						typedTiles.AddCount(tile.PreferredResourceType.Confirmed.Value, 1);
					}
				}
			}
			{
				foreach (TypedResourceGrid trg in TypedResourceGrid.GetAllOnShip(Ship))
				{
					typedTiles.AddCount(trg.ResourceType, trg.Count());
				}
				return;
			}
		}
		(Spawner as StasisShipSpawner)?.ResourcesMemory?.GetStasisTypedTiles(typedTiles);
	}

	/// <summary>
	/// Returns the total resource capacity of the ship
	/// </summary>
	public int GetUntypedTileCount()
	{
		if (Ship != null)
		{
			return FlexResourceGrid.GetAllOnShip(Ship).SelectMany((FlexResourceGrid frg) => frg).Count((FlexResourceGrid.ResourceTile tile) => !tile.PreferredResourceType.Confirmed.HasValue);
		}
		return ((Spawner as StasisShipSpawner)?.ResourcesMemory?.GetStasisUntypedTileCount()).GetValueOrDefault();
	}

	/// <summary>
	/// Adds the specified crew to the ship or spawner.
	/// If spawner, the actual CrewSoul instances will be lost and only their seeds will be added.
	/// </summary>
	/// <returns>The number of crew actually added, which may be less than the number in the queue.</returns>
	public int AddCrew(Queue<CrewSoul> souls)
	{
		if (souls == null)
		{
			throw new ArgumentNullException("souls");
		}
		if (Ship != null)
		{
			int amount = Mathx.Min(Ship.Crew.RemainingCrewCapacity, souls.Count);
			Ship.Crew.CreateCrewsAtRandomParts(amount, souls);
			return amount;
		}
		return ((Spawner as StasisShipSpawner)?.ResourcesMemory?.AddCrew(_GetSeeds())).GetValueOrDefault();
		IEnumerable<uint> _GetSeeds()
		{
			CrewSoul c;
			while (souls.TryDequeue(out c))
			{
				yield return c.AppearanceSeed;
			}
		}
	}

	/// <summary>
	/// Removes the specified number of crew from the ship or spawner, optionally using them to populate the specified soul cache.
	/// </summary>
	/// <returns>The number of crew that were removed, which may be less than the number requested.</returns>
	public int RemoveCrew(int amount, Queue<CrewSoul>? soulCache = null)
	{
		if (Ship != null)
		{
			int originalAmount = amount;
			while (amount > 0 && Ship.Crew.Assigned.Count > 0)
			{
				IReadOnlyList<CrewSoul> assigned = Ship.Crew.Assigned;
				CrewSoul c = assigned[assigned.Count - 1];
				c.Delete(killed: false);
				soulCache?.Enqueue(c);
				amount--;
			}
			return originalAmount - amount;
		}
		return ((Spawner as StasisShipSpawner)?.ResourcesMemory?.RemoveCrew(amount, soulCache)).GetValueOrDefault();
	}

	public static implicit operator MetaShip(Ship ship)
	{
		return new MetaShip(ship);
	}

	public static implicit operator MetaShip(StasisSpawner spawner)
	{
		return new MetaShip(spawner);
	}
}
