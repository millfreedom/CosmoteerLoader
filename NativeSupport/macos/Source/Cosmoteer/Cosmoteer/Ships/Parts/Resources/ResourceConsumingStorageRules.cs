using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Parts.Resources.ResourceConsumingStorage" /> components.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ResourceConsumingStorage")]
[ReflectivePortableHashing(Explicit = true)]
internal class ResourceConsumingStorageRules : BaseResourceStorageRules
{
	/// <summary>
	/// The resource threshold at which the storage triggers and consumes the threshold amount from its stores.
	/// If set to 0, the storage will trigger as soon as it has any resources, consuming all of them.
	/// </summary>
	[Serialize]
	[PortableHash]
	public ModifiableInt TriggerThreshold;

	[Serialize(Optional = true)]
	[PortableHash]
	public int MaxResources = int.MaxValue;

	public override PartComponent CreateComponent()
	{
		return new ResourceConsumingStorage(this);
	}
}
