using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a part chainable proxy.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ChainableProxy")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartChainableProxyRules : ChainablePartComponentRules
{
	[Serialize(Alias = "")]
	public ProxyRules ProxyRules;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool MatchLocation = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool MatchRotation = true;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartChainableProxy(this);
	}
}
