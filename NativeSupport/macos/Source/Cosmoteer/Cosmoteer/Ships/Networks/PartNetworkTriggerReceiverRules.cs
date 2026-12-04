using Cosmoteer.Ships.Parts;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Networks.PartNetworkTriggerReceiver" /> components.
/// <para />(<inheritdoc cref="T:Cosmoteer.Ships.Networks.PartNetworkTriggerReceiver" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "NetworkTriggerReceiver")]
internal class PartNetworkTriggerReceiverRules : OperationalPartComponentRules
{
	[Serialize(Optional = true, Alias = "")]
	[PortableHash]
	public PartNetworkFilter NetworkFilter;

	public override PartComponent CreateComponent()
	{
		return new PartNetworkTriggerReceiver(this);
	}
}
