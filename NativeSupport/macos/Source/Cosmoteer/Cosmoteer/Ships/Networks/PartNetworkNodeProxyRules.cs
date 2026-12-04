using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Networks.PartNetworkPort" /> components.
/// <para /> (<inheritdoc cref="T:Cosmoteer.Ships.Networks.PartNetworkPort" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "NetworkNodeProxy")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartNetworkNodeProxyRules : PartComponentRules
{
	[Serialize(Alias = "")]
	public ProxyRules ProxyRules;

	public override PartComponent CreateComponent()
	{
		return new PartNetworkNodeProxy(this);
	}
}
