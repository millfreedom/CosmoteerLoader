using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Crew.Pathing;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Resources;

/// <summary>
/// The interface that must be implemented by any objects that supply resources.
/// </summary>
internal interface IResourceSource
{
	/// <summary>
	/// Gets the type of resource supplied by this source.
	/// This is expected to not change during the lifetime of this source.
	/// </summary>
	ID<ResourceRules> ResourceType { get; }

	/// <summary>
	/// Gets the rules for the type of resource supplied by this source.
	/// </summary>
	ResourceRules? ResourceTypeRules => ResourceType.GetResourceRules();

	/// <summary>
	/// Gets the amount of resources currently available for pickup.
	/// </summary>
	int Resources { get; }

	/// <summary>
	/// Gets whether this source contains any resources.
	/// </summary>
	[MemberNotNullWhen(true, "ResourceTypeRules")]
	bool HasResources
	{
		[MemberNotNullWhen(true, "ResourceTypeRules")]
		get
		{
			return Resources > 0;
		}
	}

	/// <summary>
	/// Gets the priority at which resources are supplied by this source.
	/// Resources can only be supplied from this source to a resource sink of greater priority.
	/// </summary>
	int SortPriority { get; }

	/// <summary>
	/// Gets the minimum amount of resources that can be scheduled for pick-up by a single crew.
	/// </summary>
	int MinPickUp => 1;

	/// <summary>
	/// Gets the maximum amount of resources that can be picked up by a single crew.
	/// </summary>
	int MaxPickUp => ResourceTypeRules?.MaxPerNugget ?? 0;

	/// <summary>
	/// Gets the rate at which resources can be picked up by crew, in number of resources per second.
	/// </summary>
	float? PickUpRate => null;

	/// <summary>
	/// Gets whether this resource source is currently allowed to supply resources.
	/// This may be true even if there are no resources in stock.
	/// </summary>
	bool SuppliesResources => true;

	/// <summary>
	/// Gets whether this resource source is currently generating an indefinite amount of additional resources.
	/// </summary>
	bool IsGeneratingResources => false;

	/// <summary>
	/// Gets whether this source should be considered a valid source for resources.
	/// </summary>
	bool IsValidResourceSource
	{
		get
		{
			if (Sim != null && SuppliesResources)
			{
				if (!HasResources)
				{
					return IsGeneratingResources;
				}
				return true;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether this source is valid for manual player-initiated resource transfers.
	/// </summary>
	bool IsValidManualResourceSource
	{
		get
		{
			if (Sim != null)
			{
				return HasResources;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets the rate at which additional resources are expected to be generated, or 0 if no more are expected in the near future.
	/// </summary>
	float ExpectedResourceGenerationRate => 0f;

	/// <summary>
	/// Gets the SimRoot that contains this source, or null if it is not in a simulation.
	/// </summary>
	SimRoot? Sim { get; }

	/// <summary>
	/// Gets the ship that owns this source, or null if it is not owned by a source.
	/// </summary>
	Ship? Ship => null;

	/// <summary>
	/// Gets the part that owns this source, or null if it is not owned by a source.
	/// </summary>
	Part? Part => null;

	/// <summary>
	/// Gets the rectangular tile area from which resources can be picked up, or null if there is no such area.
	/// </summary>
	IntRect? TileRect => Part?.PhysicalRect;

	/// <summary>
	/// Gets the ship-relative visual center of this source.
	/// </summary>
	Vector2 Center => (Part ?? throw new NotSupportedException()).LocalCenter;

	/// <summary>
	/// Gets the world-relative visual center of this source.
	/// </summary>
	Vector2 WorldCenter => (Ship ?? throw new NotSupportedException()).TransformPointToWorld(Center);

	/// <summary>
	/// Gets the ContiguousPathSets of which this source is a member, or null if it is not possible to ever belong to a path set.
	/// </summary>
	IEnumerable<ContiguousPathSet>? ContiguousPathSets
	{
		get
		{
			Part? part = Part;
			if (part == null)
			{
				return null;
			}
			IReadOnlyList<(ContiguousPathSet Set, IntRect SubPart)>? contiguousPathSets = part.ContiguousPathSets;
			if (contiguousPathSets == null)
			{
				return null;
			}
			return contiguousPathSets.Select(((ContiguousPathSet Set, IntRect SubPart) cps) => cps.Set);
		}
	}

	/// <summary>
	/// Gets whether pickups from this source should be included in the ship-wide resource deltas.
	/// </summary>
	bool IncludeInShipDeltas => true;

	/// <summary>
	/// Gets whether crew can pickup resources from this source from the outside of its ship.
	/// </summary>
	bool AllowExternalPickup => false;

	/// <summary>
	/// If not null, overrides the pickup location when picking up from outside the ship.
	/// </summary>
	Vector2? OverrideExternalPickupLocation => null;

	/// <summary>
	/// Invoked when this source's part is added to a contiguous path set.
	/// </summary>
	event Action<ContiguousPathSet, IntRect> AddedToContiguousPathSet
	{
		add
		{
			if (Part != null)
			{
				Part.AddedToContiguousPathSet += value;
			}
		}
		remove
		{
			if (Part != null)
			{
				Part.AddedToContiguousPathSet -= value;
			}
		}
	}

	/// <summary>
	/// Invoked when this source's part is removed from a contiguous path set.
	/// </summary>
	event Action<ContiguousPathSet, IntRect> RemovedFromContiguousPathSet
	{
		add
		{
			if (Part != null)
			{
				Part.RemovedFromContiguousPathSet += value;
			}
		}
		remove
		{
			if (Part != null)
			{
				Part.RemovedFromContiguousPathSet -= value;
			}
		}
	}

	/// <summary>
	/// Returns the destination to which crew should go to pick up resources from this source.
	/// </summary>
	Destination GetPickUpDestination();

	/// <summary>
	/// Returns the location from which to start searching outward for crew.
	/// </summary>
	Destination GetCrewSearchOrigin();

	/// <summary>
	/// Attempts to give resources to the specified crew.
	/// </summary>
	/// <returns>The amount of resources that were given.</returns>
	int GiveResources(CrewSoul crew, float dt, int maxToGive = int.MaxValue, bool playSound = true);

	/// <summary>
	/// Attempts to remove the specified number of resources from this source.
	/// </summary>
	/// <returns>The actual number of resources removed.</returns>
	int SubtractResources(int amount);

	/// <summary>
	/// Returns whether this source is within sight of any of the specified team's ships.
	/// </summary>
	bool IsWithinSightOfTeam(int team);

	/// <summary>
	/// Returns whether the specified sink can be reached by crew from this source.
	/// </summary>
	bool IsSinkReachable(IResourceSink sink, bool allowDifferentShips, bool allowAirlockTraversal)
	{
		Destination pickupDest = GetPickUpDestination();
		Destination deliveryDest = sink.GetDeliveryDestination(null, pickupDest);
		Part pickupPart = pickupDest.Part;
		Part deliveryPart = deliveryDest.Part;
		Ship pickupShip = pickupPart?.Ship;
		if (pickupShip != null && pickupShip == deliveryPart?.Ship)
		{
			IntVector2? shipCell = pickupDest.ShipCell;
			if (shipCell.HasValue)
			{
				IntVector2 ourCell = shipCell.GetValueOrDefault();
				shipCell = deliveryDest.ShipCell;
				if (shipCell.HasValue)
				{
					IntVector2 theirCell = shipCell.GetValueOrDefault();
					if (pickupPart.HasPathTo(ourCell, deliveryPart, theirCell, allowAirlockTraversal))
					{
						return true;
					}
				}
				else if (pickupPart.HasPathTo(ourCell, deliveryPart, allowAirlockTraversal))
				{
					return true;
				}
			}
			else
			{
				shipCell = deliveryDest.ShipCell;
				if (shipCell.HasValue)
				{
					IntVector2 theirCell2 = shipCell.GetValueOrDefault();
					if (pickupPart.HasPathTo(deliveryPart, theirCell2, allowAirlockTraversal))
					{
						return true;
					}
				}
				else if (pickupPart.HasPathTo(deliveryPart, allowAirlockTraversal))
				{
					return true;
				}
			}
			if (allowAirlockTraversal)
			{
				if (Ship != null && !AllowExternalPickup)
				{
					shipCell = pickupDest.ShipCell;
					if (shipCell.HasValue)
					{
						IntVector2 cell = shipCell.GetValueOrDefault();
						if (!Airlock.HasContiguousWith(Part, cell))
						{
							return false;
						}
					}
					else if (!Airlock.HasContiguousWith(Part))
					{
						return false;
					}
				}
				if (sink.Ship != null && !sink.AllowExternalDelivery)
				{
					shipCell = deliveryDest.ShipCell;
					if (shipCell.HasValue)
					{
						IntVector2 cell2 = shipCell.GetValueOrDefault();
						if (!Airlock.HasContiguousWith(sink.Part, cell2))
						{
							return false;
						}
					}
					else if (!Airlock.HasContiguousWith(sink.Part))
					{
						return false;
					}
				}
				return true;
			}
			return false;
		}
		if (allowDifferentShips)
		{
			float maxDist = GameApp.Rules.Crew.LoseHomeShipWarningDistance;
			if (Ship != null && sink.Ship != null)
			{
				if (Ship.DetWorldBoundingCircle.DistanceTo(sink.Ship.DetWorldBoundingCircle) >= maxDist)
				{
					return false;
				}
			}
			else if (Ship != null)
			{
				if (Ship.DetWorldBoundingCircle.DistanceTo(deliveryDest.SpacePoint.Value) >= maxDist)
				{
					return false;
				}
			}
			else if (sink.Ship != null)
			{
				if (sink.Ship.DetWorldBoundingCircle.DistanceTo(pickupDest.SpacePoint.Value) >= maxDist)
				{
					return false;
				}
			}
			else if (deliveryDest.SpacePoint.Value.DistanceSquaredTo(pickupDest.SpacePoint.Value) >= maxDist.Squared())
			{
				return false;
			}
			if (Part != null && !AllowExternalPickup)
			{
				IntVector2? shipCell = pickupDest.ShipCell;
				if (shipCell.HasValue)
				{
					IntVector2 cell3 = shipCell.GetValueOrDefault();
					if (!Airlock.HasContiguousWith(Part, cell3))
					{
						return false;
					}
				}
				else if (!Airlock.HasContiguousWith(Part))
				{
					return false;
				}
			}
			if (sink.Part != null && !sink.AllowExternalDelivery)
			{
				IntVector2? shipCell = deliveryDest.ShipCell;
				if (shipCell.HasValue)
				{
					IntVector2 cell4 = shipCell.GetValueOrDefault();
					if (!Airlock.HasContiguousWith(sink.Part, cell4))
					{
						return false;
					}
				}
				else if (!Airlock.HasContiguousWith(sink.Part))
				{
					return false;
				}
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this source is targeting any sinks.
	/// </summary>
	bool HasTargets(ID<ResourceRules> resourceType)
	{
		return false;
	}

	/// <summary>
	/// Returns the visual location of this source in the specified ship's coordinate space.
	/// </summary>
	Vector2 GetVisualLocationOnShip(Ship ship)
	{
		if (ship == Ship)
		{
			return Center;
		}
		return ship.TransformPointFromWorld(WorldCenter);
	}
}
