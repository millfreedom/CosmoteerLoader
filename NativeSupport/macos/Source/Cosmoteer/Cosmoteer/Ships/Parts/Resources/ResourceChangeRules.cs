using Cosmoteer.Data;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// Stores rules for a resource change component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ResourceChange")]
[ReflectivePortableHashing(Explicit = true)]
internal class ResourceChangeRules : PartComponentRules
{
	[Serialize]
	[PortableHash]
	public ID<PartComponentRules> ResourceStorage;

	[Serialize]
	[PortableHash]
	public ComponentTriggerReferenceRules Trigger;

	[Serialize]
	[PortableHash]
	public ModifiableInt Amount;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new ResourceChange(this);
	}
}
