using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Roles;
using Cosmoteer.Simulation;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Resources;

/// <summary>
/// The interface that must be implemented by any objects that consume resources.
/// </summary>
internal interface IResourceSink
{
	/// <summary>
	/// Gets the type of resource consumed by this sink.
	/// </summary>
	ID<ResourceRules> ResourceType { get; }

	/// <summary>
	/// Gets the rules for the type of resource consumed by this sink.
	/// </summary>
	ResourceRules? ResourceTypeRules => ResourceType.GetResourceRules();

	/// <summary>
	/// Gets the minimum amount of remaining capacity needed before this sink is resupplied.
	/// </summary>
	int ResupplyThreshold => 1;

	/// <summary>
	/// Gets the SimRoot that contains this sink, or null if it is not in a simulation.
	/// </summary>
	SimRoot? Sim { get; }

	/// <summary>
	/// Gets the ship that owns this sink, or null if it is not owned by a sink.
	/// </summary>
	Ship? Ship => null;

	/// <summary>
	/// Gets the part that owns this sink, or null if it is not owned by a sink.
	/// </summary>
	Part? Part => null;

	/// <summary>
	/// Gets the ship to which crew can delivery resources to this sink from the inside of the ship.
	/// </summary>
	Ship? InternalDeliveryShip => Part?.Ship;

	/// <summary>
	/// Gets the human-readable name for this sink.
	/// </summary>
	string? Name => Part?.Rules.NameKey.Text;

	/// <summary>
	/// Gets the rectangular tile area to which resources can be delivered, or null if there is no such area.
	/// </summary>
	IntRect? TileRect => Part?.PhysicalRect;

	/// <summary>
	/// Gets the ship-relative visual center of this sink.
	/// </summary>
	Vector2 Center => (Part ?? throw new NotSupportedException()).LocalCenter;

	/// <summary>
	/// Gets the world-relative visual center of this sink.
	/// </summary>
	Vector2 WorldCenter => (Ship ?? throw new NotSupportedException()).TransformPointToWorld(Center);

	/// <summary>
	/// Gets whether this sink is able to receive multiple types of resources simultaneously.
	/// </summary>
	bool AllowMultipleReceivedTypes => false;

	/// <summary>
	/// Gets whether deliveries to this sink should be included in the ship-wide resource deltas.
	/// </summary>
	bool IncludeInShipDeltas => true;

	/// <summary>
	/// Gets whether crew can deliver resources to this sink from the outside of its ship.
	/// </summary>
	bool AllowExternalDelivery => false;

	/// <summary>
	/// Gets whether crew not in the same section of the ship should be allowed to be assigned to deliver resources to this sink.
	/// </summary>
	bool AllowNonContiguousCrewSearch => false;

	/// <summary>
	/// Gets whether sources not in the same section of the ship should be allowed to supply resources to this sink.
	/// </summary>
	bool AllowNonContiguousSourceSearch
	{
		get
		{
			Part part = Part;
			if (part != null)
			{
				return GetTargeters().Any((Part p) => !p.HasPathTo(part));
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether jobs delivering to this sink should be able to override exclusive crew assignment.
	/// </summary>
	bool OverrideExclusiveCrewAssignment => false;

	/// <summary>
	/// Gets whether this sink's resources are used for construction and thus should any incoming
	/// resources should not be diverted to other construction projects.
	/// </summary>
	bool IsConstructionSink => false;

	/// <summary>
	/// Gets whether this construction sink will not cancel pending constructions if the ship has a negative construction resource balance.
	/// </summary>
	bool AllowPartialConstruction
	{
		get
		{
			throw new NotSupportedException();
		}
	}

	/// <summary>
	/// Gets whether this sink is currently able to receive resources.
	/// </summary>
	bool CanReceive => true;

	/// <summary>
	/// Gets whether this sink requires resource deliveries to happen on the main scene thread.
	/// </summary>
	bool RequireMainThreadDelivery => false;

	/// <summary>
	/// If not null, overrides the delivery location when delivering from outside the ship.
	/// </summary>
	Vector2? OverrideExternalDeliveryLocation => null;

	/// <summary>
	/// Gets either the displayed or confirmed resource type of this sink.
	/// </summary>
	ID<ResourceRules> GetResourceType(MPValueType valueType)
	{
		return ResourceType;
	}

	/// <summary>
	/// Gets either the displayed or confirmed type of resource that can be manually given to this sink by the player.
	/// </summary>
	ID<ResourceRules>? GetManualReceivableResourceType(MPValueType valueType)
	{
		return ResourceType;
	}

	/// <summary>
	/// Gets the priority at which resources are consumed by this sink.
	/// Resources can only be supplied to this source from a resource source of lesser priority.
	/// This is expected to not change during the lifetime of this sink.
	/// </summary>
	int GetSortPriority(bool externalDelivery, MPValueType valueType);

	/// <summary>
	/// Gets the amount of resource capacity remaining in this sink, assuming it will be storing the specified type of resource.
	/// </summary>
	int GetRemainingCapacity(ID<ResourceRules> resourceType, bool allowPreferredTypeMismatch);

	/// <summary>
	/// Returns the destination to which crew should go to deliver resources to this sink.
	/// </summary>
	Destination GetDeliveryDestination(CrewSoul? crew, Destination? pickupDest);

	/// <summary>
	/// Gets the priority with which crews of the specified role should deliver to this sink,
	/// or null if they should not deliver to this sink.
	/// </summary>
	int? GetBaseRolePriority(Role? role, ID<ResourceRules> resourceType);

	/// <summary>
	/// Attempts to receive the specified type and amount of resources.
	/// </summary>
	/// <returns>The amount of resources received from the crew.</returns>
	int ReceiveResources(ID<ResourceRules> resourceType, int amount, bool isCrewDelivery, bool sticky, bool playSound = true);

	/// <summary>
	/// Increases or decreases the number and type of resources that are anticipated to be delivered to this sink.
	/// </summary>
	void UpdateAnticipatedDelivery(ID<ResourceRules> resourceType, MPValue<int> delta)
	{
	}

	/// <summary>
	/// Returns whether this sink is a higher priority level than the specified source.
	/// </summary>
	bool CheckPriority(IResourceSource source, bool externalDelivery, MPValueType valueType)
	{
		if (IsTargetedBy(source))
		{
			return true;
		}
		ID<ResourceRules> sourceType = source.ResourceType;
		if (IsTargeted(sourceType) || source.HasTargets(sourceType) || IsReverseTargeting(source))
		{
			return false;
		}
		return GetSortPriority(externalDelivery, valueType) > source.SortPriority;
	}

	/// <summary>
	/// Returns whether this sink is being targeted by any sources that supply the specified type of resource.
	/// </summary>
	bool IsTargeted(ID<ResourceRules> resourceType)
	{
		return false;
	}

	/// <summary>
	/// Returns whether this sink is being targeted by the specified source.
	/// </summary>
	bool IsTargetedBy(IResourceSource source)
	{
		return false;
	}

	/// <summary>
	/// Returns whether this sink is targeting as a source the specified source as a sink.
	/// </summary>
	bool IsReverseTargeting(IResourceSource source)
	{
		return false;
	}

	/// <summary>
	/// Returns all of the suppliers that are currently targeting this sink.
	/// </summary>
	IEnumerable<Part> GetTargeters()
	{
		return Enumerable.Empty<Part>();
	}

	/// <summary>
	/// Creates a new ResourceTransferJob that delivers the specified amount of resources from the specified source to this sink.
	/// </summary>
	ResourceTransferJob CreateJob(IResourceSource source, MPValue<int> resourcesRequested, float dist)
	{
		return new ResourceTransferJob(source, this, source.ResourceType, resourcesRequested, dist);
	}

	/// <summary>
	/// Returns the visual location of this sink in the specified ship's coordinate space.
	/// </summary>
	Vector2 GetVisualLocationOnShip(Ship ship, IResourceSource? fromSource)
	{
		if (ship == Ship)
		{
			return Center;
		}
		return ship.TransformPointFromWorld(WorldCenter);
	}
}
