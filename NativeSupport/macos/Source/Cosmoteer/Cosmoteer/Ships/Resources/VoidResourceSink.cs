using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Roles;
using Cosmoteer.Simulation;

namespace Cosmoteer.Ships.Resources;

/// <summary>
/// Represents an IResourceSink that no longer exists.
/// </summary>
internal class VoidResourceSink(ID<ResourceRules> type) : IResourceSink
{
	/// <summary>
	/// Gets the type of resource consumed by this sink.
	/// </summary>
	public ID<ResourceRules> ResourceType => type;

	/// <summary>
	/// Gets the SimRoot that contains this sink, or null if it is not in a simulation.
	/// </summary>
	public SimRoot? Sim => null;

	/// <summary>
	/// Gets whether this sink is currently able to receive resources.
	/// </summary>
	public bool CanReceive => false;

	/// <summary>
	/// Gets the priority at which resources are consumed by this sink.
	/// Resources can only be supplied to this source from a resource source of lesser priority.
	/// This is expected to not change during the lifetime of this sink.
	/// </summary>
	public int GetSortPriority(bool externalDelivery, MPValueType valueType)
	{
		return int.MinValue;
	}

	/// <summary>
	/// Gets the amount of resource capacity remaining in this sink, assuming it will be storing the specified type of resource.
	/// </summary>
	public int GetRemainingCapacity(ID<ResourceRules> resourceType, bool allowPreferredTypeMismatch)
	{
		return 0;
	}

	/// <summary>
	/// Returns the destination to which crew should go to deliver resources to this sink.
	/// </summary>
	public Destination GetDeliveryDestination(CrewSoul? crew, Destination? pickupDest)
	{
		return default;
	}

	/// <summary>
	/// Gets the priority with which crews of the specified role should deliver to this sink,
	/// or null if they should not deliver to this sink.
	/// </summary>
	public int? GetBaseRolePriority(Role? role, ID<ResourceRules> resourceType)
	{
		return null;
	}

	/// <summary>
	/// Attempts to receive the specified type and amount of resources.
	/// </summary>
	/// <returns>The amount of resources received from the crew.</returns>
	public int ReceiveResources(ID<ResourceRules> resourceType, int amount, bool isCrewDelivery, bool sticky, bool playSound = true)
	{
		return 0;
	}
}
