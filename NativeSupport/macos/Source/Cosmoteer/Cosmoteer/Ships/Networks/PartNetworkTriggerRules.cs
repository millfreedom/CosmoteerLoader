using Cosmoteer.Data;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Networks.PartNetworkTrigger" /> components.
/// <para />(<inheritdoc cref="T:Cosmoteer.Ships.Networks.PartNetworkTrigger" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "NetworkTrigger")]
internal class PartNetworkTriggerRules : OperationalPartComponentRules
{
	[Serialize]
	[PortableHash]
	public ComponentTriggerReferenceRules TriggerSource;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartNetworkCategory>[]? Categories;

	public override PartComponent CreateComponent()
	{
		return new PartNetworkTrigger(this);
	}
}
