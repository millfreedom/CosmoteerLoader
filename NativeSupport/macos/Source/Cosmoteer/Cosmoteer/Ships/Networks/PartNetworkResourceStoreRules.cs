using Cosmoteer.Data;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Parts;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Networks;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "NetworkResourceStore")]
internal class PartNetworkResourceStoreRules : OperationalPartComponentRules
{
	[Serialize]
	[PortableHash]
	public ID<ResourceRules> ResourceType;

	/// <summary>
	/// The backing resource storage that the store will use to provide and receive resources.
	/// </summary>
	[Serialize]
	[PortableHash]
	public ID<PartComponentRules> ResourceStorage;

	/// <summary>
	/// The amount of resources in the <see cref="F:Cosmoteer.Ships.Networks.PartNetworkResourceStoreRules.ResourceStorage" /> that are unavailable to the store.
	/// Represents a percentage of max capacity if <see cref="F:Cosmoteer.Ships.Networks.PartNetworkResourceStoreRules.ResourceLevelsAreFractions" /> is true. 
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public float ReservedResourceLevel;

	/// <summary>
	/// The resource level in the <see cref="F:Cosmoteer.Ships.Networks.PartNetworkResourceStoreRules.ResourceStorage" /> that the store is able to deposit up to.
	/// Represents a percentage of max capacity if <see cref="F:Cosmoteer.Ships.Networks.PartNetworkResourceStoreRules.ResourceLevelsAreFractions" /> is true.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public float? MaxResourceLevel;

	/// <summary>
	/// Whether the resource level values are a fraction of the <see cref="F:Cosmoteer.Ships.Networks.PartNetworkResourceStoreRules.ResourceStorage" />'s capacity, or an absolute value.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool ResourceLevelsAreFractions;

	/// <summary>
	/// Whether the store can fulfill requests for its resource from the part-network.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool AllowProviding = true;

	/// <summary>
	/// Whether the store can receive resources pushed through the part-network.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool AllowReceiving = true;

	/// <summary>
	/// The network categories of the storage.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartNetworkCategory>[]? Categories;

	public override PartComponent CreateComponent()
	{
		return new PartNetworkResourceStore(this);
	}
}
