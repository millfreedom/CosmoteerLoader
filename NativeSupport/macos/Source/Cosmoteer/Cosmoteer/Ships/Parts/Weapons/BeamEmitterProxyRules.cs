using Cosmoteer.Ships.Parts.Logic;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Weapons;

[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "BeamEmitterProxy")]
[ReflectivePortableHashing(Explicit = true)]
internal class BeamEmitterProxyRules : ChainablePartComponentRules
{
	[Serialize(Alias = "")]
	public ProxyRules ProxyRules;

	public override PartComponent CreateComponent()
	{
		return new BeamEmitterProxy(this);
	}
}
