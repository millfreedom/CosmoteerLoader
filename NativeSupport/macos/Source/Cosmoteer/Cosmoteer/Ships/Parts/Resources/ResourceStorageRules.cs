using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// Stores rules for ResourceStorage components.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ResourceStorage")]
[ReflectivePortableHashing(Explicit = true)]
internal class ResourceStorageRules : BaseResourceStorageRules
{
	[Serialize]
	[PortableHash]
	public int MaxResources;

	[Serialize(Optional = true)]
	[PortableHash]
	public int StartingResources;

	[Serialize(Optional = true)]
	[PortableHash]
	public int? InitToMaxResources;

	/// <summary>
	/// Whether the current resource level is ignored when initializing the storage to 'max'.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool IgnoreResourcesForInitToMax;

	[Serialize(Optional = true)]
	[PortableHash]
	public Time DelayBeforeReadyToUse;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool DrainOnFtlJump;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool DropResourcesWhenDestroyed;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool DropResourcesWhenRemoved;

	/// <summary>
	/// Reads a new ResourceStorageRules from the specified reader.
	/// </summary>
	/// <param name="reader"></param>
	[GenericConstructor]
	protected ResourceStorageRules(GenericSerialReader reader)
	{
		IsDrainable = true;
		reader.ReflectiveRead(this);
	}

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new ResourceStorage(this);
	}

	/// <summary>
	/// Outputs the unconditional and conditional costs for resources stored by this component.
	/// </summary>
	public override void GetStoredResourcesCosts(out int unconditionalCost, out ConditionalResourceCost? conditionalCost)
	{
		unconditionalCost = (InitToMaxResources ?? MaxResources) * ResourceTypeRules.BuyPrice;
		conditionalCost = null;
	}
}
