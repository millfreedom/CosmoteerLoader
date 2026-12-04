using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a part toggle proxy.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ToggleProxy")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartToggleProxyRules : PartComponentRules
{
	[Serialize(Alias = "")]
	public ProxyRules ProxyRules;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IsOnWhenNotConnected;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartToggleProxy(this);
	}
}
