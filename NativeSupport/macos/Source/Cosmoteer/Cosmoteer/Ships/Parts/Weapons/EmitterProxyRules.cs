using Cosmoteer.Ships.Parts.Logic;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// Stores rules for an emitter proxy.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "EmitterProxy")]
[ReflectivePortableHashing(Explicit = true)]
internal class EmitterProxyRules : ChainablePartComponentRules
{
	[Serialize(Alias = "")]
	public ProxyRules ProxyRules;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new EmitterProxy(this);
	}
}
