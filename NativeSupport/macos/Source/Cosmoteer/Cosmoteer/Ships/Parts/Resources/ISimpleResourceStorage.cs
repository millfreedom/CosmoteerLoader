using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Resources;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// The base interface for an object that stores resources.
/// </summary>
internal interface ISimpleResourceStorage : ITypedResourceComponent
{
	/// <summary>
	/// Gets the type of resource stored by this storage.
	/// </summary>
	new ID<ResourceRules> ResourceType { get; }

	ID<ResourceRules>? ITypedResourceComponent.ResourceType => ResourceType;

	/// <summary>
	/// Gets or sets the amount of resources in this storage.
	/// </summary>
	int Resources { get; set; }

	/// <summary>
	/// Gets whether this storage has any resources in it.
	/// </summary>
	bool HasResources => Resources > 0;

	/// <summary>
	/// Gets the maximum amount of resources that this storage can hold.
	/// </summary>
	int MaxResources { get; }

	/// <summary>
	/// Gets the current remaining resource capacity of this storage.
	/// </summary>
	int RemainingCapacity => MaxResources - Resources;

	/// <summary>
	/// Gets whether this storage can be drained by resource drain effects.
	/// </summary>
	bool IsDrainable { get; }

	/// <summary>
	/// Gets the storage's resistance to resource drain effects.
	/// </summary>
	float DrainResistance { get; }

	/// <summary>
	/// Adds the specified amount of resources to this resource storage.
	/// Specify a negative number to remove resource.
	/// </summary>
	void AddResources(int amount);

	/// <summary>
	/// Returns the net number of resources currently anticipated to be delivered to (positive) or removed from (negative) this storage.
	/// </summary>
	int GetAnticipatedDelta(MPValueType valueType);
}
